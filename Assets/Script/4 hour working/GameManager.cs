using System.Collections.Generic;
using Fusion;
using TMPro;
using UnityEngine;

/// <summary>Trạng thái một người trong ván, được đồng bộ cho mọi máy.</summary>
public struct PlayerSlot : INetworkStruct
{
    public int Id;
    public NetworkString<_16> Name;
    public Role Role;
    public NetworkBool Alive;
    public NetworkBool Acted;   // đã hành động trong lượt này
    public int Target;          // mục tiêu đang chọn, -1 là không chọn ai
}

public enum Ability
{
    WitchHeal,
    WitchPoison,
    WitchDone,
    AlphaToggleConvert,
}

/// <summary>
/// Điều khiển ván chơi. Chủ phòng (master client) giữ quyền ghi, các máy khác gửi lựa chọn qua RPC.
/// Toàn bộ trạng thái đều nằm trong biến mạng để ván vẫn tiếp tục khi chủ phòng rời đi.
/// </summary>
public class GameManager : NetworkBehaviour
{
    public const int MaxSlots = 12;
    private const int FirstBotId = 1000;

    public static GameManager Instance;

    [Networked] public GamePhase currentPhase { get; set; }
    [Networked] private TickTimer PhaseTimer { get; set; }
    [Networked] private float PhaseDuration { get; set; }
    [Networked, Capacity(MaxSlots)] private NetworkArray<PlayerSlot> Slots => default;
    [Networked] public int SlotCount { get; set; }
    [Networked] public int BotCount { get; set; }
    [Networked] public int NightNumber { get; set; }

    // Kết quả ban đêm
    [Networked] public int WolfVictim { get; set; }
    [Networked] public int TurnedPlayer { get; set; }        // người vừa hóa Sói đêm nay
    [Networked] public int LastGuarded { get; set; }
    // Kết quả soi được chốt lúc soi, vì vai có thể đổi ngay trong đêm đó
    [Networked] public int SeerTarget { get; set; }
    [Networked] public NetworkBool SeerSawWolf { get; set; }
    [Networked] public int AuraTarget { get; set; }
    [Networked] public NetworkBool AuraSawSpecial { get; set; }
    [Networked] public int DetectiveTarget { get; set; }
    [Networked] public NetworkBool DetectiveSawWolf { get; set; }
    [Networked] public NetworkBool DetectiveUsed { get; set; }
    [Networked] public NetworkBool WolfLynched { get; set; }  // ban ngày vừa rồi có Sói bị treo cổ
    [Networked] public NetworkBool AlphaConverting { get; set; }
    [Networked] public NetworkBool AlphaUsed { get; set; }
    [Networked] private NetworkBool HasWitch { get; set; }
    [Networked] public NetworkBool WitchSaved { get; set; }
    [Networked] public int WitchPoisonTarget { get; set; }
    [Networked] public NetworkBool HealUsed { get; set; }
    [Networked] public NetworkBool PoisonUsed { get; set; }

    // Thông báo cho cả làng
    [Networked] public int DeadByWolf { get; set; }
    [Networked] public int DeadByPoison { get; set; }
    [Networked] public int Lynched { get; set; }
    [Networked] public Role Winner { get; set; }
    [Networked] public NetworkBool TannerWon { get; set; }

    public float roleRevealDuration = 8f;
    public float nightDuration = 30f;
    public float witchDuration = 15f;
    public float dayDuration = 30f;
    public float voteDuration = 20f;
    public GameObject game_Start;
    public TMP_FontAsset uiFont;

    /// <summary>Những người đang có mặt trong phòng, theo PlayerId.</summary>
    public readonly Dictionary<int, PlayerInfo> players = new Dictionary<int, PlayerInfo>();

    private readonly System.Random rng = new System.Random();
    private GameUI ui;

    void Awake()
    {
        Instance = this;
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    public override void Spawned()
    {
        Instance = this;

        foreach (var p in FindObjectsByType<PlayerInfo>(FindObjectsSortMode.None))
            if (p.Object != null && p.Object.IsValid) RegisterPlayer(p);

        if (HasStateAuthority) ResetRound();

        ui = GameUI.Create(this);
    }

    public override void Despawned(NetworkRunner runner, bool hasState)
    {
        if (ui != null) Destroy(ui.gameObject);
    }

    public void RegisterPlayer(PlayerInfo player)
    {
        players[player.PlayerId] = player;
    }

    public void UnregisterPlayer(PlayerInfo player)
    {
        if (players.TryGetValue(player.PlayerId, out PlayerInfo current) && current == player)
            players.Remove(player.PlayerId);
    }

    #region Đọc trạng thái

    public int LocalId => Runner.LocalPlayer.PlayerId;
    public int LobbyCount => players.Count + BotCount;
    public float TimeLeft => PhaseTimer.RemainingTime(Runner) ?? 0f;
    public bool IsNight => currentPhase == GamePhase.Night || currentPhase == GamePhase.Witch;

    public PlayerSlot GetSlot(int index) => Slots.Get(index);

    public bool TryGetSlot(int id, out PlayerSlot slot)
    {
        int index = FindSlot(id);
        slot = index >= 0 ? Slots.Get(index) : default;
        return index >= 0;
    }

    /// <summary>Ban đêm và người đã chết thì không được chat.</summary>
    public bool CanLocalPlayerChat
    {
        get
        {
            if (Object == null || !Object.IsValid) return true;
            if (currentPhase == GamePhase.Waiting || currentPhase == GamePhase.Ended) return true;
            return !IsNight && TryGetSlot(LocalId, out PlayerSlot me) && me.Alive;
        }
    }

    /// <summary>Đêm đầu Sói chỉ nhận mặt nhau, chưa cắn ai.</summary>
    public bool WolvesHunt => NightNumber > 1;

    /// <summary>Sói đầu đàn được biến con mồi thành Sói, một lần mỗi ván, vào đêm ngay sau khi có Sói bị treo cổ.</summary>
    public bool AlphaCanConvert => currentPhase == GamePhase.Night && WolvesHunt && WolfLynched && !AlphaUsed;

    /// <summary>Người này có được chọn mục tiêu kia trong lượt hiện tại không.</summary>
    public bool CanChoose(PlayerSlot actor, int targetId)
    {
        if (!actor.Alive || targetId == actor.Id || !TryGetSlot(targetId, out PlayerSlot target) || !target.Alive)
            return false;

        if (currentPhase == GamePhase.Voting) return true;
        if (currentPhase != GamePhase.Night) return false;

        switch (actor.Role)
        {
            case Role.Werewolf:
            case Role.AlphaWolf: return WolvesHunt && !WerewolfRules.IsWolf(target.Role);
            case Role.Guardian: return WolvesHunt && targetId != LastGuarded;
            case Role.Seer:
            case Role.AuraSeer: return !actor.Acted;
            case Role.Detective: return !actor.Acted && !DetectiveUsed;
            default: return false;
        }
    }

    private int FindSlot(int id)
    {
        if (Object == null || !Object.IsValid) return -1;
        for (int i = 0; i < SlotCount; i++)
            if (Slots.Get(i).Id == id) return i;
        return -1;
    }

    private bool IsAlive(int id) => TryGetSlot(id, out PlayerSlot slot) && slot.Alive;

    #endregion

    #region Phòng chờ

    /// <summary>Nút Start trong scene gọi hàm này.</summary>
    public void GameStart()
    {
        if (!HasStateAuthority || currentPhase != GamePhase.Waiting) return;
        if (LobbyCount < WerewolfRules.MinPlayers || LobbyCount > MaxSlots) return;

        List<Role> roles = WerewolfRules.BuildRoles(LobbyCount);
        WerewolfRules.Shuffle(roles, rng);

        int i = 0;
        foreach (var pair in players)
        {
            string name = pair.Value.playerName.ToString();
            if (string.IsNullOrWhiteSpace(name)) name = "Người chơi " + pair.Key;
            SetNewSlot(i, pair.Key, name, roles[i]);
            i++;
        }
        for (int b = 0; b < BotCount; b++)
        {
            SetNewSlot(i, FirstBotId + b, "Bot " + (b + 1), roles[i]);
            i++;
        }

        SlotCount = i;
        HasWitch = roles.Contains(Role.Witch);
        EnterPhase(GamePhase.RoleReveal, roleRevealDuration);
    }

    /// <summary>Thêm bot chọn ngẫu nhiên, để chơi thử khi không đủ người.</summary>
    public void AddBot()
    {
        if (HasStateAuthority && currentPhase == GamePhase.Waiting && LobbyCount < MaxSlots)
            BotCount++;
    }

    public void PlayAgain()
    {
        if (HasStateAuthority && currentPhase == GamePhase.Ended) ResetRound();
    }

    private void SetNewSlot(int index, int id, string name, Role role)
    {
        Slots.Set(index, new PlayerSlot
        {
            Id = id,
            Name = name,
            Role = role,
            Alive = true,
            Target = WerewolfRules.NoTarget,
        });
    }

    private void ResetRound()
    {
        currentPhase = GamePhase.Waiting;
        PhaseTimer = TickTimer.None;
        SlotCount = 0;
        NightNumber = 0;
        HealUsed = false;
        PoisonUsed = false;
        DetectiveUsed = false;
        AlphaUsed = false;
        WolfLynched = false;
        LastGuarded = WerewolfRules.NoTarget;
        Winner = Role.None;
        TannerWon = false;
        ClearNight();
        ClearAnnouncements();
    }

    private void ClearNight()
    {
        WolfVictim = WerewolfRules.NoTarget;
        TurnedPlayer = WerewolfRules.NoTarget;
        SeerTarget = WerewolfRules.NoTarget;
        AuraTarget = WerewolfRules.NoTarget;
        DetectiveTarget = WerewolfRules.NoTarget;
        AlphaConverting = false;
        WitchPoisonTarget = WerewolfRules.NoTarget;
        WitchSaved = false;
    }

    private void ClearAnnouncements()
    {
        DeadByWolf = WerewolfRules.NoTarget;
        DeadByPoison = WerewolfRules.NoTarget;
        Lynched = WerewolfRules.NoTarget;
    }

    #endregion

    #region Lựa chọn của người chơi

    /// <summary>Chọn mục tiêu ban đêm, vote ban ngày, hoặc báo sẵn sàng vote (không có mục tiêu).</summary>
    public void Choose(int targetId) => RpcChoose(targetId);

    public void UseAbility(Ability ability, int targetId = WerewolfRules.NoTarget) => RpcUseAbility(ability, targetId);

    [Rpc(RpcSources.All, RpcTargets.StateAuthority)]
    private void RpcChoose(int targetId, RpcInfo info = default)
    {
        ApplyChoice(SenderId(info), targetId);
    }

    [Rpc(RpcSources.All, RpcTargets.StateAuthority)]
    private void RpcUseAbility(Ability ability, int targetId, RpcInfo info = default)
    {
        ApplyAbility(SenderId(info), ability, targetId);
    }

    private int SenderId(RpcInfo info) => info.Source.IsRealPlayer ? info.Source.PlayerId : LocalId;

    private void ApplyChoice(int actorId, int targetId)
    {
        int index = FindSlot(actorId);
        if (index < 0) return;

        PlayerSlot actor = Slots.Get(index);
        bool skip = targetId == WerewolfRules.NoTarget;
        if (skip ? !CanSkip(actor) : !CanChoose(actor, targetId)) return;

        if (!skip && currentPhase == GamePhase.Night) Investigate(actor.Role, targetId);

        actor.Target = targetId;
        actor.Acted = true;
        Slots.Set(index, actor);
    }

    private bool CanSkip(PlayerSlot actor)
    {
        if (!actor.Alive) return false;
        return currentPhase == GamePhase.Day || currentPhase == GamePhase.Voting
            || currentPhase == GamePhase.Night && actor.Role == Role.Detective && !actor.Acted;
    }

    private void Investigate(Role role, int targetId)
    {
        TryGetSlot(targetId, out PlayerSlot target);
        switch (role)
        {
            case Role.Seer:
                SeerTarget = targetId;
                SeerSawWolf = WerewolfRules.IsWolf(target.Role);
                break;
            case Role.AuraSeer:
                AuraTarget = targetId;
                AuraSawSpecial = WerewolfRules.HasAura(target.Role);
                break;
            case Role.Detective:
                DetectiveTarget = targetId;
                DetectiveSawWolf = WerewolfRules.IsWolf(target.Role)
                    || WerewolfRules.IsWolf(AliveNeighbour(targetId, 1).Role)
                    || WerewolfRules.IsWolf(AliveNeighbour(targetId, -1).Role);
                DetectiveUsed = true;
                break;
        }
    }

    /// <summary>Người còn sống ngồi kế bên, coi danh sách người chơi như một vòng tròn.</summary>
    private PlayerSlot AliveNeighbour(int id, int step)
    {
        int index = FindSlot(id);
        PlayerSlot slot;
        do
        {
            index = (index + step + SlotCount) % SlotCount;
            slot = Slots.Get(index);
        } while (!slot.Alive);
        return slot;
    }

    private void ApplyAbility(int actorId, Ability ability, int targetId)
    {
        int index = FindSlot(actorId);
        if (index < 0) return;

        PlayerSlot actor = Slots.Get(index);
        if (!actor.Alive) return;

        if (ability == Ability.AlphaToggleConvert)
        {
            if (actor.Role == Role.AlphaWolf && AlphaCanConvert) AlphaConverting = !AlphaConverting;
            return;
        }

        if (currentPhase != GamePhase.Witch || actor.Role != Role.Witch || actor.Acted) return;

        switch (ability)
        {
            case Ability.WitchHeal:
                if (HealUsed || WolfVictim == WerewolfRules.NoTarget) return;
                HealUsed = true;
                WitchSaved = true;
                break;
            case Ability.WitchPoison:
                if (PoisonUsed || targetId == actorId || !IsAlive(targetId)) return;
                PoisonUsed = true;
                WitchPoisonTarget = targetId;
                break;
            case Ability.WitchDone:
                actor.Acted = true;
                Slots.Set(index, actor);
                break;
        }
    }

    #endregion

    #region Vòng lặp ván chơi (chỉ chạy trên máy chủ phòng)

    public override void FixedUpdateNetwork()
    {
        if (!HasStateAuthority) return;
        if (currentPhase == GamePhase.Waiting || currentPhase == GamePhase.Ended) return;

        if (RemoveLeavers() && TryEndGame()) return;

        RunBots();

        if (PhaseTimer.ExpiredOrNotRunning(Runner) || EveryoneActed()) NextPhase();
    }

    private void EnterPhase(GamePhase phase, float duration)
    {
        for (int i = 0; i < SlotCount; i++)
        {
            PlayerSlot slot = Slots.Get(i);
            slot.Acted = false;
            slot.Target = WerewolfRules.NoTarget;
            Slots.Set(i, slot);
        }

        currentPhase = phase;
        PhaseDuration = duration;
        PhaseTimer = TickTimer.CreateFromSeconds(Runner, duration);
    }

    private void NextPhase()
    {
        switch (currentPhase)
        {
            case GamePhase.RoleReveal:
                StartNight();
                break;

            case GamePhase.Night:
                ResolveNightActions();
                // Lượt phù thủy vẫn diễn ra khi phù thủy đã chết, để không lộ vai
                if (HasWitch) EnterPhase(GamePhase.Witch, witchDuration);
                else Dawn();
                break;

            case GamePhase.Witch:
                Dawn();
                break;

            case GamePhase.Day:
                EnterPhase(GamePhase.Voting, voteDuration);
                break;

            case GamePhase.Voting:
                int target = WerewolfRules.ResolveDayVotes(Votes(_ => true), AliveCount());
                ClearAnnouncements();
                WolfLynched = false;
                if (Kill(target))
                {
                    Lynched = target;
                    TryGetSlot(target, out PlayerSlot lynched);
                    WolfLynched = WerewolfRules.IsWolf(lynched.Role);
                    // Thằng ngố thắng riêng, các phe khác vẫn chơi tiếp
                    if (lynched.Role == Role.Tanner) TannerWon = true;
                }
                if (!TryEndGame()) StartNight();
                break;
        }
    }

    private void StartNight()
    {
        NightNumber++;
        ClearNight();
        EnterPhase(GamePhase.Night, nightDuration);
    }

    private void ResolveNightActions()
    {
        int prey = WolvesHunt ? WerewolfRules.ResolveWolfVotes(Votes(WerewolfRules.IsWolf)) : WerewolfRules.NoTarget;

        List<int> guarded = Votes(role => role == Role.Guardian);
        LastGuarded = guarded.Count > 0 ? guarded[0] : WerewolfRules.NoTarget;

        if (!TryGetSlot(prey, out PlayerSlot victim) || prey == LastGuarded) return;

        if (victim.Role == Role.Cursed)
        {
            TurnIntoWolf(prey);
        }
        else if (AlphaConverting && AlphaCanConvert && Votes(role => role == Role.AlphaWolf).Count > 0)
        {
            AlphaUsed = true;
            TurnIntoWolf(prey);
        }
        else
        {
            WolfVictim = prey;
        }
    }

    private void TurnIntoWolf(int id)
    {
        int index = FindSlot(id);
        PlayerSlot slot = Slots.Get(index);
        slot.Role = Role.Werewolf;
        Slots.Set(index, slot);
        TurnedPlayer = id;
    }

    private void Dawn()
    {
        ClearAnnouncements();
        if (!WitchSaved && Kill(WolfVictim)) DeadByWolf = WolfVictim;
        if (Kill(WitchPoisonTarget)) DeadByPoison = WitchPoisonTarget;
        if (!TryEndGame()) EnterPhase(GamePhase.Day, dayDuration);
    }

    /// <summary>Lựa chọn của những người còn sống có vai phù hợp.</summary>
    private List<int> Votes(System.Predicate<Role> match)
    {
        var votes = new List<int>();
        for (int i = 0; i < SlotCount; i++)
        {
            PlayerSlot slot = Slots.Get(i);
            if (slot.Alive && slot.Acted && match(slot.Role)) votes.Add(slot.Target);
        }
        return votes;
    }

    private int AliveCount()
    {
        int alive = 0;
        for (int i = 0; i < SlotCount; i++)
            if (Slots.Get(i).Alive) alive++;
        return alive;
    }

    private bool Kill(int id)
    {
        int index = FindSlot(id);
        if (index < 0) return false;

        PlayerSlot slot = Slots.Get(index);
        if (!slot.Alive) return false;

        slot.Alive = false;
        Slots.Set(index, slot);
        return true;
    }

    private bool TryEndGame()
    {
        var alive = new List<Role>();
        for (int i = 0; i < SlotCount; i++)
        {
            PlayerSlot slot = Slots.Get(i);
            if (slot.Alive) alive.Add(slot.Role);
        }

        Role winner = WerewolfRules.GetWinner(alive);
        if (winner == Role.None) return false;

        Winner = winner;
        currentPhase = GamePhase.Ended;
        PhaseTimer = TickTimer.None;
        return true;
    }

    private bool EveryoneActed()
    {
        bool anyoneNeeded = false;
        for (int i = 0; i < SlotCount; i++)
        {
            PlayerSlot slot = Slots.Get(i);
            if (!slot.Alive || !NeedsToAct(slot.Role)) continue;
            if (!slot.Acted) return false;
            anyoneNeeded = true;
        }

        // Bầy sói chưa thống nhất thì chờ tới hết giờ
        if (currentPhase == GamePhase.Night && WolvesHunt
            && WerewolfRules.ResolveWolfVotes(Votes(WerewolfRules.IsWolf)) == WerewolfRules.NoTarget) return false;
        return anyoneNeeded;
    }

    private bool NeedsToAct(Role role)
    {
        switch (currentPhase)
        {
            case GamePhase.Night:
                if (WerewolfRules.IsWolf(role) || role == Role.Guardian) return WolvesHunt;
                if (role == Role.Detective) return !DetectiveUsed || DetectiveTarget != WerewolfRules.NoTarget;
                return role == Role.Seer || role == Role.AuraSeer;
            case GamePhase.Witch: return role == Role.Witch;
            case GamePhase.Day:
            case GamePhase.Voting: return true;
            default: return false;
        }
    }

    /// <summary>Người thoát giữa ván được tính là đã chết.</summary>
    private bool RemoveLeavers()
    {
        bool changed = false;
        for (int i = 0; i < SlotCount; i++)
        {
            PlayerSlot slot = Slots.Get(i);
            if (slot.Alive && slot.Id < FirstBotId && !IsInRoom(slot.Id)) changed |= Kill(slot.Id);
        }
        return changed;
    }

    private bool IsInRoom(int id)
    {
        foreach (PlayerRef player in Runner.ActivePlayers)
            if (player.PlayerId == id) return true;
        return false;
    }

    #endregion

    #region Bot chơi thử

    private void RunBots()
    {
        if (BotCount == 0 || PhaseDuration - TimeLeft < 2f) return;

        for (int i = 0; i < SlotCount; i++)
        {
            PlayerSlot bot = Slots.Get(i);
            if (bot.Id < FirstBotId || !bot.Alive || !NeedsToAct(bot.Role)) continue;

            bool wolfTurn = currentPhase == GamePhase.Night && WerewolfRules.IsWolf(bot.Role);
            if (wolfTurn || currentPhase == GamePhase.Voting)
                FollowOthers(bot, wolfTurn);
            else if (bot.Acted)
                continue;
            else if (currentPhase == GamePhase.Day)
                ApplyChoice(bot.Id, WerewolfRules.NoTarget);
            else if (currentPhase == GamePhase.Witch)
                RunWitchBot(bot.Id);
            else
                ApplyChoice(bot.Id, RandomTarget(bot));
        }
    }

    /// <summary>Bot sói và bot vote chờ người thật tới nửa lượt, rồi chọn theo họ hoặc theo bot đã chọn trước.</summary>
    private void FollowOthers(PlayerSlot bot, bool wolvesOnly)
    {
        int humanPick = WerewolfRules.NoTarget, botPick = WerewolfRules.NoTarget;
        bool waiting = false;
        for (int i = 0; i < SlotCount; i++)
        {
            PlayerSlot other = Slots.Get(i);
            if (!other.Alive || other.Id == bot.Id || wolvesOnly && !WerewolfRules.IsWolf(other.Role)) continue;
            bool human = other.Id < FirstBotId;
            if (human && !other.Acted) waiting = true;
            if (!other.Acted || !CanChoose(bot, other.Target)) continue;
            if (human) humanPick = other.Target;
            else botPick = other.Target;
        }

        if (humanPick != WerewolfRules.NoTarget)
        {
            if (bot.Target != humanPick) ApplyChoice(bot.Id, humanPick);
            return;
        }
        if (bot.Acted || waiting && TimeLeft > PhaseDuration / 2f) return;

        if (bot.Role == Role.AlphaWolf && AlphaCanConvert && !AlphaConverting)
            ApplyAbility(bot.Id, Ability.AlphaToggleConvert, WerewolfRules.NoTarget);
        ApplyChoice(bot.Id, botPick != WerewolfRules.NoTarget ? botPick : RandomTarget(bot));
    }

    private void RunWitchBot(int id)
    {
        if (rng.Next(2) == 0) ApplyAbility(id, Ability.WitchHeal, WerewolfRules.NoTarget);
        ApplyAbility(id, Ability.WitchDone, WerewolfRules.NoTarget);
    }

    private int RandomTarget(PlayerSlot bot)
    {
        var targets = new List<int>();
        for (int i = 0; i < SlotCount; i++)
        {
            int id = Slots.Get(i).Id;
            if (CanChoose(bot, id)) targets.Add(id);
        }
        return targets.Count == 0 ? WerewolfRules.NoTarget : targets[rng.Next(targets.Count)];
    }

    #endregion
}

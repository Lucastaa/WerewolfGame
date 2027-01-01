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

public enum WitchAction
{
    Skip,
    Heal,
    Poison,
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
    [Networked] public int SeerTarget { get; set; }
    [Networked] public NetworkBool WitchSaved { get; set; }
    [Networked] public int WitchPoisonTarget { get; set; }
    [Networked] public NetworkBool HealUsed { get; set; }
    [Networked] public NetworkBool PoisonUsed { get; set; }

    // Thông báo cho cả làng
    [Networked] public int DeadByWolf { get; set; }
    [Networked] public int DeadByPoison { get; set; }
    [Networked] public int Lynched { get; set; }
    [Networked] public Role Winner { get; set; }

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
        Winner = Role.None;
        ClearNight();
        ClearAnnouncements();
    }

    private void ClearNight()
    {
        WolfVictim = WerewolfRules.NoTarget;
        SeerTarget = WerewolfRules.NoTarget;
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

    /// <summary>Sói chọn con mồi, tiên tri soi, cả làng vote, hoặc báo sẵn sàng vote ban ngày.</summary>
    public void Choose(int targetId) => RpcChoose(targetId);

    public void UseWitchAction(WitchAction action, int targetId = WerewolfRules.NoTarget) =>
        RpcWitchAction(action, targetId);

    [Rpc(RpcSources.All, RpcTargets.StateAuthority)]
    private void RpcChoose(int targetId, RpcInfo info = default)
    {
        ApplyChoice(SenderId(info), targetId);
    }

    [Rpc(RpcSources.All, RpcTargets.StateAuthority)]
    private void RpcWitchAction(WitchAction action, int targetId, RpcInfo info = default)
    {
        ApplyWitchAction(SenderId(info), action, targetId);
    }

    private int SenderId(RpcInfo info) => info.Source.IsRealPlayer ? info.Source.PlayerId : LocalId;

    private void ApplyChoice(int actorId, int targetId)
    {
        int index = FindSlot(actorId);
        if (index < 0) return;

        PlayerSlot actor = Slots.Get(index);
        if (!actor.Alive) return;

        bool skip = targetId == WerewolfRules.NoTarget;
        if (!skip && (targetId == actorId || !IsAlive(targetId))) return;

        switch (currentPhase)
        {
            case GamePhase.Night when actor.Role == Role.Werewolf:
                if (!skip && TryGetSlot(targetId, out PlayerSlot prey) && prey.Role == Role.Werewolf) return;
                break;
            case GamePhase.Night when actor.Role == Role.Seer:
                if (actor.Acted) return;   // mỗi đêm chỉ soi một người
                SeerTarget = targetId;
                break;
            case GamePhase.Day:
                if (!skip) return;         // ban ngày chỉ có nút sẵn sàng
                break;
            case GamePhase.Voting:
                break;
            default:
                return;
        }

        actor.Target = targetId;
        actor.Acted = true;
        Slots.Set(index, actor);
    }

    private void ApplyWitchAction(int actorId, WitchAction action, int targetId)
    {
        int index = FindSlot(actorId);
        if (currentPhase != GamePhase.Witch || index < 0) return;

        PlayerSlot witch = Slots.Get(index);
        if (!witch.Alive || witch.Role != Role.Witch || witch.Acted) return;

        switch (action)
        {
            case WitchAction.Heal:
                if (HealUsed || WolfVictim == WerewolfRules.NoTarget) return;
                HealUsed = true;
                WitchSaved = true;
                break;
            case WitchAction.Poison:
                if (PoisonUsed || NightNumber <= 1 || targetId == actorId || !IsAlive(targetId)) return;
                PoisonUsed = true;
                WitchPoisonTarget = targetId;
                break;
        }

        witch.Acted = true;
        Slots.Set(index, witch);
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
                WolfVictim = WerewolfRules.ResolveWolfVotes(Votes(Role.Werewolf), rng);
                // Lượt phù thủy luôn diễn ra, kể cả khi phù thủy đã chết, để không lộ vai
                EnterPhase(GamePhase.Witch, witchDuration);
                break;

            case GamePhase.Witch:
                ClearAnnouncements();
                if (!WitchSaved && Kill(WolfVictim)) DeadByWolf = WolfVictim;
                if (Kill(WitchPoisonTarget)) DeadByPoison = WitchPoisonTarget;
                if (!TryEndGame()) EnterPhase(GamePhase.Day, dayDuration);
                break;

            case GamePhase.Day:
                EnterPhase(GamePhase.Voting, voteDuration);
                break;

            case GamePhase.Voting:
                int target = WerewolfRules.ResolveDayVotes(Votes(Role.None));
                ClearAnnouncements();
                if (Kill(target)) Lynched = target;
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

    /// <summary>Phiếu của những người còn sống. Role.None nghĩa là lấy phiếu của mọi vai.</summary>
    private List<int> Votes(Role onlyRole)
    {
        var votes = new List<int>();
        for (int i = 0; i < SlotCount; i++)
        {
            PlayerSlot slot = Slots.Get(i);
            if (slot.Alive && slot.Acted && (onlyRole == Role.None || slot.Role == onlyRole))
                votes.Add(slot.Target);
        }
        return votes;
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
        return anyoneNeeded;
    }

    private bool NeedsToAct(Role role)
    {
        switch (currentPhase)
        {
            case GamePhase.Night: return role == Role.Werewolf || role == Role.Seer;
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
            if (bot.Id < FirstBotId || !bot.Alive || bot.Acted || !NeedsToAct(bot.Role)) continue;

            if (currentPhase == GamePhase.Day)
                ApplyChoice(bot.Id, WerewolfRules.NoTarget);
            else if (currentPhase == GamePhase.Witch)
                RunWitchBot(bot.Id);
            else
                ApplyChoice(bot.Id, RandomTarget(bot));
        }
    }

    private void RunWitchBot(int id)
    {
        bool heal = !HealUsed && WolfVictim != WerewolfRules.NoTarget && rng.Next(2) == 0;
        ApplyWitchAction(id, heal ? WitchAction.Heal : WitchAction.Skip, WerewolfRules.NoTarget);
    }

    private int RandomTarget(PlayerSlot bot)
    {
        var targets = new List<int>();
        for (int i = 0; i < SlotCount; i++)
        {
            PlayerSlot slot = Slots.Get(i);
            bool packMate = currentPhase == GamePhase.Night && bot.Role == Role.Werewolf && slot.Role == Role.Werewolf;
            if (slot.Alive && slot.Id != bot.Id && !packMate) targets.Add(slot.Id);
        }
        return targets.Count == 0 ? WerewolfRules.NoTarget : targets[rng.Next(targets.Count)];
    }

    #endregion
}

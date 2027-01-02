using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Giao diện tạm cho ván chơi, dựng hoàn toàn bằng code. Chỉ đọc trạng thái từ GameManager
/// và gửi lựa chọn của người chơi, không chứa luật chơi.
/// </summary>
public class GameUI : MonoBehaviour
{
    private const float RefreshInterval = 0.15f;
    private const int Columns = 4;

    private static readonly Color PanelColor = new Color(0.10f, 0.11f, 0.18f, 0.88f);
    private static readonly Color TileColor = new Color(0.20f, 0.22f, 0.33f, 0.95f);
    private static readonly Color TargetColor = new Color(0.72f, 0.33f, 0.16f, 1f);
    private static readonly Color SelectedColor = new Color(0.85f, 0.62f, 0.12f, 1f);
    private static readonly Color DeadColor = new Color(0.16f, 0.16f, 0.16f, 0.8f);
    private static readonly Color ButtonColor = new Color(0.16f, 0.50f, 0.36f, 1f);

    private class Tile
    {
        public GameObject root;
        public Image background;
        public Image avatar;
        public Button button;
        public TMP_Text label;
        public int playerId;
    }

    private class ActionButton
    {
        public GameObject root;
        public RectTransform rect;
        public TMP_Text label;
        public System.Action onClick;
    }

    private GameManager game;
    private RoleCardDisplay cards;
    private TMP_Text title;
    private TMP_Text message;
    private TMP_Text roleText;
    private Image roleCard;
    private GameObject rolePanel;
    private readonly List<Tile> tiles = new List<Tile>();
    private readonly List<ActionButton> actions = new List<ActionButton>();
    private int usedActions;
    private bool pickingPoison;
    private float nextRefresh;

    public static GameUI Create(GameManager game)
    {
        var go = new GameObject("GameUI", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        var canvas = go.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 10;

        var scaler = go.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1080, 1920);
        scaler.matchWidthOrHeight = 1f;   // camera 2D cũng co giãn theo chiều cao

        var ui = go.AddComponent<GameUI>();
        ui.game = game;
        ui.cards = game.GetComponent<RoleCardDisplay>();
        ui.Build();
        return ui;
    }

    void Update()
    {
        if (Time.unscaledTime < nextRefresh) return;
        Refresh();
    }

    #region Cập nhật

    private void Refresh()
    {
        nextRefresh = Time.unscaledTime + RefreshInterval;
        if (game == null || game.Object == null || !game.Object.IsValid) return;

        usedActions = 0;
        bool inGame = game.TryGetSlot(game.LocalId, out PlayerSlot me);
        if (game.currentPhase != GamePhase.Witch) pickingPoison = false;

        title.text = TitleText();
        message.text = MessageText(inGame, me);
        RefreshRole(inGame, me);
        RefreshTiles(inGame, me);
        RefreshActions(inGame, me);

        LayoutActions();

        if (game.game_Start != null)
            game.game_Start.SetActive(game.currentPhase == GamePhase.Waiting && game.HasStateAuthority
                                      && game.LobbyCount >= WerewolfRules.MinPlayers);
    }

    private string TitleText()
    {
        string seconds = $" ({Mathf.CeilToInt(game.TimeLeft)}s)";
        switch (game.currentPhase)
        {
            case GamePhase.Waiting: return $"Phòng chờ: {game.LobbyCount} người";
            case GamePhase.RoleReveal: return "Xem vai của bạn" + seconds;
            case GamePhase.Night: return $"Đêm {game.NightNumber}" + seconds;
            case GamePhase.Witch: return $"Đêm {game.NightNumber}: lượt Phù thủy" + seconds;
            case GamePhase.Day: return "Ban ngày: thảo luận" + seconds;
            case GamePhase.Voting: return "Vote treo cổ" + seconds;
            default:
                return game.Winner == Role.Werewolf ? "Phe Sói thắng!"
                    : game.Winner == Role.Villager ? "Dân làng thắng!"
                    : RoleName(game.Winner) + " thắng!";
        }
    }

    private string MessageText(bool inGame, PlayerSlot me)
    {
        switch (game.currentPhase)
        {
            case GamePhase.Waiting:
                if (game.LobbyCount < WerewolfRules.MinPlayers)
                    return $"Cần ít nhất {WerewolfRules.MinPlayers} người để bắt đầu.";
                return game.HasStateAuthority ? "Đủ người rồi, bấm Start để chia bài." : "Chờ chủ phòng bắt đầu.";
            case GamePhase.Ended:
                return VoteResult() + (game.TannerWon ? "Thằng ngố cũng thắng vì đã bị treo cổ." : "Vai của mọi người đã được lật.");
        }

        if (!inGame) return "Ván đang diễn ra, bạn xem trước nhé. Ván sau sẽ có bạn.";

        string news = game.currentPhase == GamePhase.Day ? NightResult()
            : game.currentPhase == GamePhase.Night ? VoteResult()
            : "";
        if (!me.Alive) return news + "Bạn đã chết, hãy theo dõi tiếp.";

        switch (game.currentPhase)
        {
            case GamePhase.RoleReveal:
                return "Nhớ vai của bạn và đừng để lộ.";
            case GamePhase.Night:
                return news + NightPrompt(me);
            case GamePhase.Witch when me.Role == Role.Witch:
                return WitchText(me);
            case GamePhase.Day:
                if (game.TurnedPlayer == me.Id) return news + "Bạn đã bị cắn và hóa thành Sói!";
                return news + (InvestigationResult(me) ?? "Cùng bàn xem ai là Sói.");
            case GamePhase.Voting:
                return me.Acted ? "Đã vote. Bạn vẫn đổi được khi chưa hết giờ." : "Chọn người cần treo cổ. Phải có hơn nửa làng đồng ý.";
            default:
                return news + "Đêm xuống, cả làng đi ngủ.";
        }
    }

    private string NightResult()
    {
        string wolf = NameWithRole(game.DeadByWolf);
        string poison = NameWithRole(game.DeadByPoison);
        if (wolf == null && poison == null) return "Đêm qua không ai chết.\n";
        string names = wolf == null ? poison : poison == null ? wolf : wolf + " và " + poison;
        return $"Đêm qua {names} đã chết.\n";
    }

    private string NightPrompt(PlayerSlot me)
    {
        if (WerewolfRules.IsWolf(me.Role))
        {
            if (!game.WolvesHunt) return "Đêm đầu Sói chỉ nhận mặt nhau, chưa cắn ai.";
            if (me.Role == Role.AlphaWolf && game.AlphaCanConvert)
                return game.AlphaConverting ? "Con mồi đêm nay sẽ hóa Sói. Chọn một người." : "Bạn có thể biến con mồi đêm nay thành Sói.";
            return "Chọn một người để cắn. Cả bầy phải chọn giống nhau.";
        }

        switch (me.Role)
        {
            case Role.Guardian when game.WolvesHunt:
                return me.Acted ? "Đã che chở. Bạn vẫn đổi được khi chưa hết giờ." : "Chọn một người để che chở, không lặp lại người đêm trước.";
            case Role.Seer when !me.Acted:
                return "Chọn một người để soi có phải Sói không.";
            case Role.AuraSeer when !me.Acted:
                return "Chọn một người để xem có vai đặc biệt không.";
            case Role.Detective when !me.Acted && !game.DetectiveUsed:
                return "Chọn một người để điều tra cùng hai người ngồi cạnh. Cả ván chỉ dùng một lần.";
        }
        return InvestigationResult(me) ?? "Đêm xuống, cả làng đi ngủ.";
    }

    private string VoteResult()
    {
        // Ván có thể kết thúc sau ban đêm, khi đó báo người chết trong đêm
        if (game.DeadByWolf != WerewolfRules.NoTarget || game.DeadByPoison != WerewolfRules.NoTarget)
            return NightResult();
        if (game.Lynched != WerewolfRules.NoTarget) return $"{NameWithRole(game.Lynched)} đã bị treo cổ.\n";
        return game.currentPhase == GamePhase.Night && game.NightNumber > 1 ? "Không ai bị treo cổ.\n" : "";
    }

    private string InvestigationResult(PlayerSlot me)
    {
        string name;
        switch (me.Role)
        {
            case Role.Seer:
                name = NameOf(game.SeerTarget);
                return name == null ? null : name + (game.SeerSawWolf ? " LÀ Sói." : " không phải Sói.");
            case Role.AuraSeer:
                name = NameOf(game.AuraTarget);
                return name == null ? null : name + (game.AuraSawSpecial ? " có vai đặc biệt." : " là Dân làng hoặc Ma sói thường.");
            case Role.Detective:
                name = NameOf(game.DetectiveTarget);
                return name == null ? null : (game.DetectiveSawWolf ? "Có Sói" : "Không có Sói") + $" trong nhóm {name} và hai người ngồi cạnh.";
            default:
                return null;
        }
    }

    private string WitchText(PlayerSlot me)
    {
        if (me.Acted) return "Bạn đã xong lượt.";
        if (pickingPoison) return "Chọn người để đầu độc.";
        if (game.WitchSaved) return "Bạn đã cứu người bị cắn.";
        string victim = NameOf(game.WolfVictim);
        if (victim == null) return "Đêm nay không ai bị Sói cắn chết.";
        return game.HealUsed ? "Đêm nay có người bị cắn. Bạn đã hết thuốc cứu." : $"{victim} bị Sói cắn. Bạn cứu không?";
    }

    private void RefreshRole(bool inGame, PlayerSlot me)
    {
        bool show = inGame && game.currentPhase != GamePhase.Waiting;
        rolePanel.SetActive(show);
        roleText.text = show ? $"Bạn là {RoleName(me.Role)}\n{RoleHint(me.Role)}" : "";

        Sprite sprite = show && cards != null ? cards.GetSprite(me.Role) : null;
        roleCard.gameObject.SetActive(sprite != null);
        roleCard.sprite = sprite;
    }

    private void RefreshTiles(bool inGame, PlayerSlot me)
    {
        int count = 0;
        if (game.currentPhase == GamePhase.Waiting)
        {
            foreach (var pair in game.players)
            {
                if (pair.Value == null || count >= tiles.Count) continue;
                string name = pair.Value.playerName.ToString();
                if (pair.Key == game.LocalId) name += " (bạn)";
                ShowTile(count++, pair.Key, name, TileColor, false);
            }
            for (int b = 0; b < game.BotCount && count < tiles.Count; b++)
                ShowTile(count++, WerewolfRules.NoTarget, "Bot " + (b + 1), TileColor, false);
        }
        else
        {
            for (; count < game.SlotCount; count++)
            {
                PlayerSlot slot = game.GetSlot(count);
                bool canPick = inGame && CanPick(me, slot);
                bool selected = inGame && me.Acted && me.Target == slot.Id && ShowsOwnPick(me);
                Color color = !slot.Alive ? DeadColor : selected ? SelectedColor : canPick ? TargetColor : TileColor;
                ShowTile(count, slot.Id, SlotLabel(inGame, me, slot), color, canPick);
            }
        }

        for (int i = count; i < tiles.Count; i++) tiles[i].root.SetActive(false);
    }

    private void ShowTile(int index, int playerId, string label, Color color, bool clickable)
    {
        Tile tile = tiles[index];
        tile.root.SetActive(true);
        tile.playerId = playerId;
        tile.label.text = label;
        tile.background.color = color;
        tile.button.interactable = clickable;

        Sprite avatar = null;
        if (game.players.TryGetValue(playerId, out PlayerInfo info) && info != null) avatar = info.Avatar;
        else foreach (PlayerInfo any in game.players.Values) if (any != null) { avatar = any.Avatar; break; }
        tile.avatar.sprite = avatar;
        tile.avatar.enabled = avatar != null;
    }

    private string SlotLabel(bool inGame, PlayerSlot me, PlayerSlot slot)
    {
        string text = slot.Name.ToString();
        if (slot.Id == game.LocalId) text += " (bạn)";
        if (!slot.Alive) text += "\nĐã chết";

        bool packMate = inGame && WerewolfRules.IsWolf(me.Role) && WerewolfRules.IsWolf(slot.Role) && slot.Id != me.Id;
        if (game.currentPhase == GamePhase.Ended || packMate || !slot.Alive) text += "\n" + RoleName(slot.Role);

        int votes = VisibleVotes(inGame, me, slot.Id);
        if (votes > 0) text += $"\n{votes} phiếu";
        return text;
    }

    /// <summary>Phiếu ban ngày công khai. Ban đêm chỉ Sói thấy phiếu của bầy.</summary>
    private int VisibleVotes(bool inGame, PlayerSlot me, int targetId)
    {
        bool day = game.currentPhase == GamePhase.Voting;
        bool pack = game.currentPhase == GamePhase.Night && inGame && WerewolfRules.IsWolf(me.Role);
        if (!day && !pack) return 0;

        int votes = 0;
        for (int i = 0; i < game.SlotCount; i++)
        {
            PlayerSlot voter = game.GetSlot(i);
            if (voter.Alive && voter.Acted && voter.Target == targetId && (day || WerewolfRules.IsWolf(voter.Role))) votes++;
        }
        return votes;
    }

    private bool ShowsOwnPick(PlayerSlot me)
    {
        return game.currentPhase == GamePhase.Voting || game.currentPhase == GamePhase.Night;
    }

    private bool CanPick(PlayerSlot me, PlayerSlot target)
    {
        if (game.currentPhase != GamePhase.Witch) return game.CanChoose(me, target.Id);
        return pickingPoison && me.Alive && me.Role == Role.Witch && !me.Acted && target.Alive && target.Id != me.Id;
    }

    private void OnTileClicked(Tile tile)
    {
        if (!game.TryGetSlot(game.LocalId, out PlayerSlot me) || !game.TryGetSlot(tile.playerId, out PlayerSlot target)) return;
        if (!CanPick(me, target)) return;

        if (game.currentPhase == GamePhase.Witch)
        {
            game.UseAbility(Ability.WitchPoison, target.Id);
            pickingPoison = false;
        }
        else game.Choose(target.Id);
        nextRefresh = 0f;
    }

    private void RefreshActions(bool inGame, PlayerSlot me)
    {
        switch (game.currentPhase)
        {
            case GamePhase.Waiting:
                // Bot chỉ để chơi thử trong Editor hoặc bản Development
                if (game.HasStateAuthority && Debug.isDebugBuild && game.LobbyCount < GameManager.MaxSlots)
                    AddAction("+ Bot", game.AddBot);
                return;
            case GamePhase.Ended:
                if (game.HasStateAuthority) AddAction("Chơi lại", game.PlayAgain);
                return;
        }

        if (!inGame || !me.Alive || me.Acted) return;

        if (game.currentPhase == GamePhase.Day)
            AddAction("Sẵn sàng vote", () => game.Choose(WerewolfRules.NoTarget));
        else if (game.currentPhase == GamePhase.Voting)
            AddAction("Bỏ phiếu trắng", () => game.Choose(WerewolfRules.NoTarget));
        else if (me.Role == Role.AlphaWolf && game.AlphaCanConvert)
            AddAction(game.AlphaConverting ? "Cắn bình thường" : "Hóa Sói con mồi", () => game.UseAbility(Ability.AlphaToggleConvert));
        else if (game.currentPhase == GamePhase.Night && me.Role == Role.Detective && !game.DetectiveUsed)
            AddAction("Để đêm khác", () => game.Choose(WerewolfRules.NoTarget));
        else if (game.currentPhase == GamePhase.Witch && me.Role == Role.Witch)
        {
            if (pickingPoison)
            {
                AddAction("Quay lại", () => pickingPoison = false);
                return;
            }
            if (!game.HealUsed && game.WolfVictim != WerewolfRules.NoTarget)
                AddAction("Cứu", () => game.UseAbility(Ability.WitchHeal));
            if (!game.PoisonUsed)
                AddAction("Đầu độc", () => pickingPoison = true);
            AddAction("Xong", () => game.UseAbility(Ability.WitchDone));
        }
    }

    private void LayoutActions()
    {
        // Ở phòng chờ, nút Start của scene đã chiếm chỗ phía dưới nên đưa nút lên vùng thẻ vai đang trống
        float y = game.currentPhase == GamePhase.Waiting ? -8f : -130f;
        for (int i = 0; i < actions.Count; i++)
        {
            actions[i].root.SetActive(i < usedActions);
            actions[i].rect.anchoredPosition = new Vector2((i - (usedActions - 1) / 2f) * 345f, y);
        }
    }

    private void AddAction(string label, System.Action onClick)
    {
        ActionButton button = actions[usedActions++];
        button.label.text = label;
        button.onClick = onClick;
    }

    /// <summary>Người chết được lật bài, nên thông báo kèm vai.</summary>
    private string NameWithRole(int id) =>
        game.TryGetSlot(id, out PlayerSlot slot) ? $"{slot.Name} ({RoleName(slot.Role)})" : null;

    private string NameOf(int id) => game.TryGetSlot(id, out PlayerSlot slot) ? slot.Name.ToString() : null;

    private static string RoleName(Role role)
    {
        switch (role)
        {
            case Role.Villager: return "Dân làng";
            case Role.Werewolf: return "Ma sói";
            case Role.Seer: return "Tiên tri";
            case Role.Witch: return "Phù thủy";
            case Role.AlphaWolf: return "Sói đầu đàn";
            case Role.Guardian: return "Bác sĩ";
            case Role.Cursed: return "Bán sói";
            case Role.Tanner: return "Thằng ngố";
            case Role.AuraSeer: return "Thầy bói";
            case Role.Detective: return "Thám tử";
            case Role.SerialKiller: return "Sát nhân";
            default: return role.ToString();
        }
    }

    private static string RoleHint(Role role)
    {
        switch (role)
        {
            case Role.Villager: return "Tìm ra Sói và vote treo cổ.";
            case Role.Werewolf: return "Từ đêm thứ hai, cùng bầy cắn một người.";
            case Role.Seer: return "Mỗi đêm soi một người có phải Sói không.";
            case Role.Witch: return "Có 1 thuốc cứu và 1 thuốc độc, được dùng cả hai trong một đêm.";
            case Role.AlphaWolf: return "Một lần mỗi ván, sau khi có Sói bị treo cổ, được biến con mồi thành Sói.";
            case Role.Guardian: return "Mỗi đêm che chở một người khác, không chọn một người hai đêm liền.";
            case Role.Cursed: return "Là dân làng, nhưng bị Sói cắn thì hóa Sói.";
            case Role.Tanner: return "Bạn thắng nếu bị cả làng treo cổ.";
            case Role.AuraSeer: return "Mỗi đêm xem một người có vai đặc biệt không.";
            case Role.Detective: return "Một lần mỗi ván, biết trong 3 người ngồi cạnh nhau có Sói không.";
            default: return "";
        }
    }

    #endregion

    #region Dựng giao diện

    // Tọa độ tính từ tâm màn hình 1080x1920. Khung chat của scene nằm ở nửa dưới, từ khoảng y = -180.
    private void Build()
    {
        RectTransform header = Panel("Header", new Vector2(0, 845), new Vector2(1040, 210));
        title = Label(header, "Title", new Vector2(0, 60), new Vector2(1000, 70), 46);
        message = Label(header, "Message", new Vector2(0, -35), new Vector2(1000, 120), 34);

        for (int i = 0; i < GameManager.MaxSlots; i++)
        {
            float x = (i % Columns - (Columns - 1) / 2f) * 262f;
            float y = 620f - i / Columns * 222f;
            tiles.Add(CreateTile(new Vector2(x, y)));
        }

        RectTransform role = Panel("Role", new Vector2(0, -8), new Vector2(1040, 150));
        rolePanel = role.gameObject;
        roleCard = Child(role, "Card", new Vector2(-455, 0), new Vector2(110, 140)).gameObject.AddComponent<Image>();
        roleCard.preserveAspect = true;
        roleCard.raycastTarget = false;
        roleText = Label(role, "Text", new Vector2(55, 0), new Vector2(880, 140), 32);

        for (int i = 0; i < 3; i++) actions.Add(CreateAction());
    }

    private Tile CreateTile(Vector2 position)
    {
        var tile = new Tile();
        RectTransform rect = Child(transform, "Player", position, new Vector2(250, 210));
        tile.root = rect.gameObject;
        tile.background = tile.root.AddComponent<Image>();
        tile.button = tile.root.AddComponent<Button>();
        KeepColorWhenDisabled(tile.button);
        tile.button.onClick.AddListener(() => OnTileClicked(tile));

        tile.avatar = Child(rect, "Avatar", new Vector2(0, 50), new Vector2(100, 100)).gameObject.AddComponent<Image>();
        tile.avatar.preserveAspect = true;
        tile.avatar.raycastTarget = false;
        tile.label = Label(rect, "Name", new Vector2(0, -52), new Vector2(240, 100), 26);
        return tile;
    }

    private ActionButton CreateAction()
    {
        var action = new ActionButton();
        RectTransform rect = Child(transform, "Action", Vector2.zero, new Vector2(330, 84));
        action.rect = rect;
        action.root = rect.gameObject;
        action.root.AddComponent<Image>().color = ButtonColor;
        action.root.AddComponent<Button>().onClick.AddListener(() =>
        {
            action.onClick?.Invoke();
            nextRefresh = 0f;
        });
        action.label = Label(rect, "Label", Vector2.zero, new Vector2(320, 80), 34);
        return action;
    }

    private RectTransform Panel(string objectName, Vector2 position, Vector2 size)
    {
        RectTransform rect = Child(transform, objectName, position, size);
        var image = rect.gameObject.AddComponent<Image>();
        image.color = PanelColor;
        image.raycastTarget = false;
        return rect;
    }

    private TMP_Text Label(Transform parent, string objectName, Vector2 position, Vector2 size, float fontSize)
    {
        var text = Child(parent, objectName, position, size).gameObject.AddComponent<TextMeshProUGUI>();
        if (game.uiFont != null) text.font = game.uiFont;
        text.fontSizeMax = fontSize;
        text.fontSizeMin = fontSize * 0.5f;
        text.enableAutoSizing = true;
        text.alignment = TextAlignmentOptions.Center;
        text.color = Color.white;
        text.richText = false;   // tên người chơi không được chèn thẻ định dạng
        text.raycastTarget = false;
        return text;
    }

    private static RectTransform Child(Transform parent, string objectName, Vector2 position, Vector2 size)
    {
        var rect = new GameObject(objectName, typeof(RectTransform)).GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
        return rect;
    }

    private static void KeepColorWhenDisabled(Button button)
    {
        ColorBlock colors = button.colors;
        colors.disabledColor = Color.white;
        button.colors = colors;
    }

    #endregion
}

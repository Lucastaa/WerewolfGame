using UnityEngine;
using Fusion;

/// <summary>
/// Đại diện cho một người chơi trong phòng. Mỗi máy sở hữu PlayerInfo của chính mình,
/// còn vai trò và trạng thái sống/chết nằm trong GameManager (máy chủ phòng giữ).
/// </summary>
public class PlayerInfo : NetworkBehaviour
{
    [Networked] public NetworkString<_16> playerName { get; set; }

    public Sprite Avatar { get; private set; }

    /// <summary>Số của người chơi trong phòng, không đổi trong suốt ván.</summary>
    public int PlayerId { get; private set; }

    public Role role => TryGetSlot(out PlayerSlot slot) ? slot.Role : Role.None;
    public bool isAlive => TryGetSlot(out PlayerSlot slot) && slot.Alive;

    public override void Spawned()
    {
        PlayerId = Object.StateAuthority.PlayerId;

        if (Object.HasStateAuthority)
            playerName = LoginManager.LocalPlayerName ?? "";

        // GameUI vẽ avatar trong ô người chơi, nên ẩn bản nằm ngoài màn chơi
        var sprite = GetComponent<SpriteRenderer>();
        if (sprite != null)
        {
            Avatar = sprite.sprite;
            sprite.enabled = false;
        }

        if (GameManager.Instance != null)
            GameManager.Instance.RegisterPlayer(this);
    }

    public override void Despawned(NetworkRunner runner, bool hasState)
    {
        if (GameManager.Instance != null)
            GameManager.Instance.UnregisterPlayer(this);
    }

    private bool TryGetSlot(out PlayerSlot slot)
    {
        slot = default;
        return GameManager.Instance != null && GameManager.Instance.TryGetSlot(PlayerId, out slot);
    }
}

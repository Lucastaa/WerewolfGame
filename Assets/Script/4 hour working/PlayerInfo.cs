using UnityEngine;
using Fusion;
using System;

public enum Role
{
    None,
    Villager,
    Werewolf,
    Seer,
    Witch,
    Hunter,
    Guardian,
    Cupid,
    SerialKiller
}

public class PlayerInfo : NetworkBehaviour
{
    [Header("Basic Info")]
    [Networked] public NetworkString<_16> playerName { get; set; }
    [Networked] public int actorNumber { get; set; } 
    [Networked] public Role role { get; set; }

    [Header("Game State")]
    [Networked] public bool isAlive { get; set; } = true;
    [Networked] public bool isLover { get; set; } = false;
    [Networked] public bool isProtected { get; set; } = false;
    [Networked] public bool isVoted { get; set; } = false;

    [Header("UI + Avatar")]
    public GameObject uiCard;
    public Sprite villagerSprite;
    public Sprite werewolfSprite;
    public Sprite seerSprite;
    public Sprite witchSprite;

    public override void Spawned()
    {
        if (Object.HasStateAuthority)
        {
            playerName = LoginManager.LocalPlayerName;
        }
        
        // Register this player to GameManager
        if (GameManager.Instance != null)
        {
            GameManager.Instance.RegisterPlayer(this);
        }
    }

    public void Initialize(string name)
    {
        if (Object.HasStateAuthority)
        {
            playerName = name;
        }
    }

    public void StartVote()
    {
        if (!isAlive) return;

        if (Object.HasStateAuthority)
        {
            // Gọi mở UI vote
            Debug.Log("Hiển thị UI vote xử tử cho " + role);
        }
    }

    #region Role Setup

    [Rpc(RpcSources.All, RpcTargets.StateAuthority)]
    public void RpcAssignRole(Role assignedRole)
    {
        role = assignedRole;
        Debug.Log($"[PlayerInfo] {playerName} được gán vai trò {role}");
        
        // After assigning role, we might want to trigger UI update on the client
        // This could be done via OnChanged if needed, but for now we'll just log
    }

    public bool HasNightAction()
    {
        return role == Role.Werewolf || role == Role.Seer ||
               role == Role.Witch || role == Role.Hunter ||
               role == Role.Guardian || role == Role.SerialKiller;
    }

    #endregion

    #region Status Control

    public void KillPlayer()
    {
        if (Object.HasStateAuthority)
        {
            isAlive = false;
        }
        Debug.Log($"[PlayerInfo] {playerName} đã chết.");
    }

    public void RevivePlayer()
    {
        if (Object.HasStateAuthority)
        {
            isAlive = true;
        }
        Debug.Log($"[PlayerInfo] {playerName} được hồi sinh.");
    }

    public void Protect()
    {
        if (Object.HasStateAuthority)
        {
            isProtected = true;
        }
    }

    public void RemoveProtection()
    {
        if (Object.HasStateAuthority)
        {
            isProtected = false;
        }
    }
    //me

    public void SetAsLover()
    {
        if (Object.HasStateAuthority)
        {
            isLover = true;
        }
    }

    #endregion
}

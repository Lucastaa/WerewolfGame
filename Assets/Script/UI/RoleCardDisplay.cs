using UnityEngine;
using UnityEngine.UI;
using Fusion;

public class RoleCardDisplay : MonoBehaviour
{
    public Image roleCardImage;
    public Sprite villagerSprite;
    public Sprite werewolfSprite;
    public Sprite seerSprite;
    public Sprite witchSprite;

    private PlayerInfo playerInfo;

    void Start()
    {
        playerInfo = GetComponent<PlayerInfo>();

        if (playerInfo.Object.HasStateAuthority)
        {
            ShowCard(playerInfo.role);
        }
        else
        {
            if (roleCardImage != null)
                roleCardImage.gameObject.SetActive(false);
            Debug.Log("Nguoi choi chua co role");
        }
    }
    
    public void ShowCard(Role role)
    {
        if (roleCardImage == null) return;

        roleCardImage.gameObject.SetActive(true);
        switch (role)
        {
            case Role.Villager:
                roleCardImage.sprite = villagerSprite;
                break;
            case Role.Werewolf:
                roleCardImage.sprite = werewolfSprite;
                break;
            case Role.Seer:
                roleCardImage.sprite = seerSprite;
                break;
            case Role.Witch:
                roleCardImage.sprite = witchSprite;
                break;
            default:
                roleCardImage.gameObject.SetActive(false);
                break;
        }
    }
}
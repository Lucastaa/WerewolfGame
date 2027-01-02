using UnityEngine;
using UnityEngine.UI;

public class RoleCardDisplay : MonoBehaviour
{
    public Image roleCardImage;
    public Sprite villagerSprite;
    public Sprite werewolfSprite;
    public Sprite seerSprite;
    public Sprite witchSprite;

    /// <summary>Hình lá bài của một vai, hoặc null nếu vai đó chưa có hình.</summary>
    public Sprite GetSprite(Role role)
    {
        switch (role)
        {
            case Role.Villager: return villagerSprite;
            case Role.Werewolf:
            case Role.AlphaWolf: return werewolfSprite;
            case Role.Seer: return seerSprite;
            case Role.Witch: return witchSprite;
            default: return null;
        }
    }

    public void ShowCard(Role role)
    {
        if (roleCardImage == null) return;

        roleCardImage.sprite = GetSprite(role);
        roleCardImage.gameObject.SetActive(roleCardImage.sprite != null);
    }
}

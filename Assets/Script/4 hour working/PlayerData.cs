// using Photon.Pun;
// using Photon.Realtime;
using System.Runtime.CompilerServices;
using UnityEngine;
using UnityEngine.UI;

public class PlayerData : MonoBehaviour
{
    public Role roleType;
    // public BaseRole role;
    public bool IsAlive = true;
    public bool isWinner = false; // Biến này để xác định người chơi có thắng hay không

    public Text roleText; // Hiện tạm vai trò

    void Start()
    {
        // if (photonView.IsMine)
        // {
        //     /// GameManager.Instance.RegisterPlayer(this);
        // }
        //
        // if (PhotonNetwork.IsMasterClient && photonView.IsMine)
        // {
        //     AssignRandomRole();
        // }
        //
        // if (roleText != null)
        // {
        //     roleText.text = "Vai: " + roleType.ToString();
        // }
    }
    public void ResetState()
    {
        IsAlive = true;
        // if (role != null)
        // {
        //     role = null;
        // }

        gameObject.SetActive(true); // bật lại nhân vật

        // Reset các UI, animation liên quan nếu có
    }
    public int GetXPReward()
    {
        return isWinner ? 100 : 30;
    }

    void AssignRandomRole()
    {
        // // Đây là bản đơn giản, bạn có thể thay bằng hệ thống phân vai hoàn chỉnh
        // Role randomRole = (Role)Random.Range(0, System.Enum.GetValues(typeof(Role)).Length);
        // photonView.RPC("SetRole", RpcTarget.AllBuffered, (int)randomRole);
    }

    public void StartVote()
    {
        // if (!IsAlive) return;
        //
        // if (photonView.IsMine)
        // {
        //     // Gọi mở UI vote
        //     Debug.Log("Hiển thị UI vote xử tử cho " + roleType);
        // }
    }
    public void KillPlayer()
    {
        if (!IsAlive) return;

        IsAlive = false;
        // Debug.Log($"{photonView.Owner.NickName} đã chết");

        gameObject.SetActive(false); // Ẩn nhân vật
        // role?.OnDeath();             // Nếu là Hunter, mở UI bắn

        // Có thể thêm animation chết ở đây
    }

    public void Kill()
    {
        IsAlive = false;
        // Debug.Log("Người chơi " + photonView.Owner.NickName + " đã chết (" + roleType + ")");
        // Có thể hiển thị hiệu ứng chết ở đây
        // role?.OnDeath();
    }

    // [PunRPC]
    public void SetRole(int roleValue)
    {
        // roleType = (Role)roleValue;
        // role = RoleFactory.CreateRole(roleType, photonView.Owner);
        //
        // if (photonView.IsMine)
        // {
        //     // Hiển thị vai trò UI riêng cho bản thân
        //     Debug.Log("Bạn là: " + roleType.ToString());
        //     if (roleText != null)
        //         roleText.text = "Bạn là: " + roleType.ToString();
        // }
        // else
        // {
        //     // Đối với người khác: không hiển thị gì
        //     if (roleText != null)
        //         roleText.text = "Người chơi khác";
        // }
    }

    // [PunRPC]
    public void ShowWitchUI(int victimActor)
    {
        // if (role is WitchRole)
        // {
        //     UIWitchPanel.Instance.SetVictim(victimActor);
        //     UIWitchPanel.Instance.Open((WitchRole)role);
        // }
    }

}
// using UnityEngine;
// using UnityEngine.UI;
// // using Photon.Pun;
// // using Photon.Realtime;
//
// public class UIWitchPanel : MonoBehaviour
// {
//     public static UIWitchPanel Instance;
//
//     public GameObject healButton;
//     public GameObject killButton;
//     public GameObject skipButton;
//
//     public Transform killTargetList;
//     public GameObject killButtonPrefab;
//
//     private int victimActor = -1;
//     private WitchRole myRole;
//
//     void Awake()
//     {
//         Instance = this;
//         gameObject.SetActive(false);
//     }
//
//     public void Open(WitchRole role)
//     {
//         myRole = role;
//         gameObject.SetActive(true);
//
//         // Chỉ hiện nút cứu nếu còn thuốc
//         healButton.SetActive(role.hasHealPotion && victimActor != -1);
//         killButton.SetActive(role.hasKillPotion);
//         skipButton.SetActive(true);
//
//         ClearKillTargets();
//         // foreach (Player p in PhotonNetwork.PlayerList)
//         // {
//         //     if (p.ActorNumber == PhotonNetwork.LocalPlayer.ActorNumber) continue;
//         //
//         //     GameObject btn = Instantiate(killButtonPrefab, killTargetList);
//         //     btn.GetComponentInChildren<Text>().text = p.NickName;
//         //
//         //     btn.GetComponent<Button>().onClick.AddListener(() =>
//         //     {
//         //         UseKillPotion(p.ActorNumber);
//         //         gameObject.SetActive(false);
//         //     });
//         // }
//     }
//
//     public void SetVictim(int actorNumber)
//     {
//         victimActor = actorNumber;
//     }
//
//     // public void UseHealPotion()
//     // {
//     //     if (!myRole.hasHealPotion) return;
//     //
//     //     PhotonView.Get(GameManager.Instance).RPC("WitchHeal", RpcTarget.MasterClient, victimActor);
//     //     myRole.hasHealPotion = false;
//     //     gameObject.SetActive(false);
//     // }
//     //
//     // public void UseKillPotion(int targetActor)
//     // {
//     //     if (!myRole.hasKillPotion) return;
//     //
//     //     PhotonView.Get(GameManager.Instance).RPC("WitchKill", RpcTarget.MasterClient, targetActor);
//     //     myRole.hasKillPotion = false;
//     //     gameObject.SetActive(false);
//     // }
//
//     public void Skip()
//     {
//         gameObject.SetActive(false);
//     }
//
//     void ClearKillTargets()
//     {
//         foreach (Transform child in killTargetList)
//             Destroy(child.gameObject);
//     }
// }

using UnityEngine;
using UnityEngine.UI;
// using Photon.Pun;
// using Photon.Realtime;

public class UISeerPanel : MonoBehaviour
{
    public static UISeerPanel Instance;
    public Transform listContainer;
    public GameObject buttonPrefab;

    void Awake()
    {
        Instance = this;
        gameObject.SetActive(false);
    }

    public void Open()
    {
        gameObject.SetActive(true);
        foreach (Transform child in listContainer)
        {
            Destroy(child.gameObject);
        }

        // foreach (Player p in PhotonNetwork.PlayerList)
        // {
        //     if (p.ActorNumber == PhotonNetwork.LocalPlayer.ActorNumber) continue;
        //
        //     GameObject btn = Instantiate(buttonPrefab, listContainer);
        //     btn.GetComponentInChildren<Text>().text = p.NickName;
        //
        //     btn.GetComponent<Button>().onClick.AddListener(() =>
        //     {
        //         PhotonView.Get(GameManager.Instance).RPC("SeerRequestCheck", RpcTarget.MasterClient, p.ActorNumber, PhotonNetwork.LocalPlayer.ActorNumber);
        //         gameObject.SetActive(false);
        //     });
        // }
    }
}

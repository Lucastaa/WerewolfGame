using UnityEngine;
using UnityEngine.UI;
// using Photon.Pun;
// using Photon.Realtime;

public class UISerialKillerKillPanel : MonoBehaviour
{
    public static UISerialKillerKillPanel Instance;

    public GameObject buttonPrefab;
    public Transform content;

    void Awake()
    {
        Instance = this;
        gameObject.SetActive(false);
    }

    public void Open()
    {
        gameObject.SetActive(true);

        foreach (Transform child in content)
            Destroy(child.gameObject);

        // foreach (Player p in PhotonNetwork.PlayerList)
        // {
        //     if (p.ActorNumber == PhotonNetwork.LocalPlayer.ActorNumber) continue;
        //
        //     PlayerInfo pd = GameManager.Instance.GetPlayerData(p.ActorNumber);
        //     if (pd == null || !pd.isAlive) continue;
        //
        //     GameObject btn = Instantiate(buttonPrefab, content);
        //     btn.GetComponentInChildren<Text>().text = p.NickName;
        //
        //     int target = p.ActorNumber;
        //     btn.GetComponent<Button>().onClick.AddListener(() =>
        //     {
        //         PhotonView.Get(GameManager.Instance).RPC("SerialKillerKill", RpcTarget.MasterClient, target);
        //         gameObject.SetActive(false);
        //     });
        // }
    }
}

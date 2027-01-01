using UnityEngine;
using UnityEngine.UI;
// using Photon.Pun;
// using Photon.Realtime;

public class UIHunterShootPanel : MonoBehaviour
{
    public static UIHunterShootPanel Instance;

    public Transform listContainer;
    public GameObject buttonPrefab;
    public Button skipButton;

    void Awake()
    {
        Instance = this;
        gameObject.SetActive(false);

        skipButton.onClick.AddListener(() =>
        {
            gameObject.SetActive(false);
        });
    }

    public void Open()
    {
        gameObject.SetActive(true);

        foreach (Transform child in listContainer)
            Destroy(child.gameObject);

        // foreach (Player p in PhotonNetwork.PlayerList)
        // {
        //     PlayerInfo pd = GameManager.Instance.GetPlayerData(p.ActorNumber);
        //     if (pd == null || !pd.isAlive || p.ActorNumber == PhotonNetwork.LocalPlayer.ActorNumber)
        //         continue;
        //
        //     GameObject btn = Instantiate(buttonPrefab, listContainer);
        //     btn.GetComponentInChildren<Text>().text = p.NickName;
        //
        //     int targetActor = p.ActorNumber;
        //     btn.GetComponent<Button>().onClick.AddListener(() =>
        //     {
        //         PhotonView.Get(GameManager.Instance).RPC("HunterShoot", RpcTarget.MasterClient, targetActor);
        //         gameObject.SetActive(false);
        //     });
        // }
    }
}

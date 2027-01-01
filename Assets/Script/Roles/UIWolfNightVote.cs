using UnityEngine;
using UnityEngine.UI;
// using Photon.Pun;
// using Photon.Realtime;
using System.Collections.Generic;

public class UIWolfNightVote : MonoBehaviour
{
    public static UIWolfNightVote Instance;

    public Transform voteListContainer;
    public GameObject voteButtonPrefab;

    private void Awake()
    {
        Instance = this;
        gameObject.SetActive(false);
    }

    public void Open()
    {
        ClearButtons();
        gameObject.SetActive(true);

        // foreach (Player player in PhotonNetwork.PlayerList)
        // {
        //     GameObject btnObj = Instantiate(voteButtonPrefab, voteListContainer);
        //     btnObj.GetComponentInChildren<Text>().text = player.NickName;
        //
        //     btnObj.GetComponent<Button>().onClick.AddListener(() =>
        //     {
        //         VoteTarget(player.ActorNumber);
        //         gameObject.SetActive(false);
        //     });
        // }
    }

    void ClearButtons()
    {
        foreach (Transform child in voteListContainer)
        {
            Destroy(child.gameObject);
        }
    }

    public void VoteTarget(int targetActorNumber)
    {
        // PhotonView.Get(GameManager.Instance).RPC("RegisterNightVote", RpcTarget.MasterClient, PhotonNetwork.LocalPlayer.ActorNumber, targetActorNumber);
    }
}

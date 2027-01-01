using UnityEngine;
// using Photon.Pun;
// using Photon.Realtime;
using UnityEngine.UI;
using System.Collections.Generic;

public class RoomUIManager : MonoBehaviour
{
    public Transform playerListContainer;
    public GameObject playerEntryPrefab;

    Dictionary<int, GameObject> playerEntries = new Dictionary<int, GameObject>();

    void Start()
    {
        // foreach (Player player in PhotonNetwork.PlayerList)
        // {
        //     AddPlayerEntry(player);
        // }
    }

    // void AddPlayerEntry(Player player)
    // {
    //     GameObject entry = Instantiate(playerEntryPrefab, playerListContainer);
    //     entry.GetComponentInChildren<Text>().text = player.NickName;
    //     playerEntries[player.ActorNumber] = entry;
    // }
    //
    // void RemovePlayerEntry(Player player)
    // {
    //     if (playerEntries.TryGetValue(player.ActorNumber, out GameObject entry))
    //     {
    //         Destroy(entry);
    //         playerEntries.Remove(player.ActorNumber);
    //     }
    // }
    //
    // public override void OnPlayerEnteredRoom(Player newPlayer)
    // {
    //     AddPlayerEntry(newPlayer);
    // }
    //
    // public override void OnPlayerLeftRoom(Player otherPlayer)
    // {
    //     RemovePlayerEntry(otherPlayer);
    // }
}

using UnityEngine;
using UnityEngine.UI;
// using Photon.Pun;
// using Photon.Realtime;
using UnityEngine.SceneManagement;
using TMPro;

public class LobbyManager : MonoBehaviour
{
    public TMP_InputField roomInput;
    public Button createButton;
    public Button joinRandomButton;

    void Start()
    {
        createButton.onClick.AddListener(CreateRoom);
        joinRandomButton.onClick.AddListener(JoinRandomRoom);
    }

    void CreateRoom()
    {
        string roomName = roomInput.text == "" ? "Room_" + Random.Range(1000, 9999) : roomInput.text;
        // PhotonNetwork.CreateRoom(roomName, new RoomOptions { MaxPlayers = 9 });
    }

    void JoinRandomRoom()
    {
        // PhotonNetwork.JoinRandomRoom();
    }

    // public override void OnJoinRandomFailed(short code, string msg)
    // {
    //     CreateRoom();
    //     Debug.LogWarning("Join room failed.");
    // }
    //
    // public override void OnJoinedRoom()
    // {
    //     Debug.Log("Đã vào phòng");
    //     SceneManager.LoadScene("GameScene");
    // }
}

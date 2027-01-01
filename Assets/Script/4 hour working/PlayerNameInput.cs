using UnityEngine;
using UnityEngine.UI;
// using Photon.Pun;
using TMPro;

public class PlayerNameInput : MonoBehaviour
{
    public TMP_InputField nameInput;

    void Start()
    {
        string savedName = PlayerPrefs.GetString("PlayerName", "");
        nameInput.text = savedName;
    }
    // public void SaveName()
    // {
    //     PhotonNetwork.NickName = nameInput.text;
    //     PlayerPrefs.SetString("PlayerName", nameInput.text);
    //     Debug.Log("Player name saved: " + PhotonNetwork.NickName);
    // }
}

using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Fusion;

 public class Connect : MonoBehaviour
{
    public Button lobbyButton;
    void Start()
    {
        lobbyButton.interactable = true;
        Debug.Log("Chào mừng " + LoginManager.LocalPlayerName);
    }
    public void LoadGameScene()
    {
        FindObjectOfType<NetworkHandler>().StartGameAndLoadScene();
    }
}

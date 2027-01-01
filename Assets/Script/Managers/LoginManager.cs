using UnityEngine;
using UnityEngine.UI;
using TMPro;
using Fusion;
using UnityEngine.SceneManagement;

public class LoginManager : MonoBehaviour
{
    [Header("UI Elements")]
    public TMP_InputField inputPlayerName;
    public Button loginButton;
    public TMP_Text statusText;
    public static string LocalPlayerName;

    private void Start()
    {
        loginButton.onClick.AddListener(OnLoginClicked);
    }
    public void OnLoginClicked()
    {
        string playerName = inputPlayerName.text;

        if (string.IsNullOrEmpty(playerName))
        {
            statusText.text = "Tên không được để trống.";
            return;
        }
        LocalPlayerName = playerName;
        statusText.text = "Đang đăng nhập...";
        
        SceneManager.LoadScene("MainMenuScene");
    }
}

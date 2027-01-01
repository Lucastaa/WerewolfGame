using UnityEngine;
using UnityEngine.UI;

public class UIEndGamePanel : MonoBehaviour
{
    public static UIEndGamePanel Instance;
    public Text endText;

    void Awake() => Instance = this;

    public void Show(string message)
    {
        gameObject.SetActive(true);
        endText.text = message;
    }
}

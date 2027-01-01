using UnityEngine;
using UnityEngine.UI;

public class UI : MonoBehaviour
{
    public Text roleText;

    void Start()
    {
        roleText.text = "Vai trò: " + GetComponent<PlayerInfo>().role.ToString();
    }

}

using UnityEngine;
public class PlayerProgressManager : MonoBehaviour
{
    public static PlayerProgressManager Instance;

    public int TotalXP => PlayerPrefs.GetInt("TotalXP", 0);
    public int Level => Mathf.FloorToInt(TotalXP / 300);

    void Awake()
    {
        if (Instance == null) { Instance = this; DontDestroyOnLoad(gameObject); }
        else Destroy(gameObject);
    }

    public void AddXP(int amount)
    {
        int xp = TotalXP + amount;
        PlayerPrefs.SetInt("TotalXP", xp);
    }
}

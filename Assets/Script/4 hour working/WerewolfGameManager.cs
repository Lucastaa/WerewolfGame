using Fusion;
using UnityEngine;

public class WerewolfGameManager : NetworkBehaviour
{
    public static WerewolfGameManager Instance;

    [Networked, OnChangedRender(nameof(OnPhaseChanged))]
    public GamePhase CurrentPhase { get; set; }

    public override void Spawned()
    {
        Instance = this;
    }

    void OnPhaseChanged()
    {
        Debug.Log($"Current Phase: {CurrentPhase}");
        UpdateUIByPhase(CurrentPhase);
    }
    void UpdateUIByPhase(GamePhase phase) 
    {
        // Control UI based on Phase
        switch (phase) 
        {
            case GamePhase.Night:
                // Example: Night UI, show Card Gallery for wolf player choose
                Debug.Log("It night... Be quiet!");
                break;
            case GamePhase.Day:
                // Example: Turn off card gallery, start discussing
                Debug.Log("It's morning now!");
                break;
        }
    }

    public void ChangePhase(GamePhase newPhase)
    {
        if (Object.HasStateAuthority)
        {
            CurrentPhase = newPhase;
        }
    }
}

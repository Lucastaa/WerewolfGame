using UnityEngine;
using UnityEngine.UI;
using Fusion;
using System.Collections.Generic;

public class UIVotingPanel : MonoBehaviour
{
    public static UIVotingPanel Instance;

    public Transform voteListContainer;
    public GameObject voteButtonPrefab;
    public Button skipVoteButton;

    void Awake()
    {
        if (Instance == null) Instance = this;
        gameObject.SetActive(false);

        if (skipVoteButton != null)
        {
            skipVoteButton.onClick.AddListener(() =>
            {
                SubmitVote(-1); // -1 = skip vote
                gameObject.SetActive(false);
            });
        }
    }

    public void Open()
    {
        gameObject.SetActive(true);
        ClearButtons();

        if (GameManager.Instance == null) return;

        foreach (var playerPair in GameManager.Instance.players)
        {
            int playerId = playerPair.Key;
            PlayerInfo pd = playerPair.Value;

            if (pd == null || !pd.isAlive || pd.Object.HasStateAuthority)
                continue;

            GameObject btn = Instantiate(voteButtonPrefab, voteListContainer);
            Text txt = btn.GetComponentInChildren<Text>();
            if (txt != null) txt.text = pd.playerName.ToString();

            btn.GetComponent<Button>().onClick.AddListener(() =>
            {
                SubmitVote(playerId);
                gameObject.SetActive(false);
            });
        }
    }

    void SubmitVote(int targetId)
    {
        if (GameManager.Instance != null && GameManager.Instance.Runner.LocalPlayer != null)
        {
            // We need a way to get the local player's ID in GameManager's player map
            // For now, let's assume we can find our own PlayerInfo
            foreach (var p in GameManager.Instance.players.Values)
            {
                if (p.Object.HasStateAuthority)
                {
                    GameManager.Instance.RpcRegisterDayVote((int)p.Object.Id.Raw, targetId);
                    break;
                }
            }
        }
    }

    void ClearButtons()
    {
        foreach (Transform child in voteListContainer)
            Destroy(child.gameObject);
    }
}

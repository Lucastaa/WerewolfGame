using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Fusion;
using System;
using System.Linq;

public enum GamePhase
{
    Waiting,
    Day,
    Voting,
    Night,
    Ended,
}

public class GameManager : NetworkBehaviour
{
    public static GameManager Instance;

    [Networked, OnChangedRender(nameof(OnPhaseChanged))]
    public GamePhase currentPhase { get; set; } = GamePhase.Waiting;

    private int nightVictim = -1;
    private bool witchSaved = false;
    private int witchKillTarget = -1;

    public float nightDuration = 30f;
    public float dayDuration = 30f;
    public float voteDuration = 20f;
    public GameObject game_Start;

    // Local player list (synchronized via NetworkObjects)
    public Dictionary<int, PlayerInfo> players = new Dictionary<int, PlayerInfo>();
    
    private Dictionary<int, int> nightVotes = new Dictionary<int, int>();
    private List<int> playersToKill = new List<int>();
    private Dictionary<int, int> dayVotes = new Dictionary<int, int>();

    void Awake()
    {
        if (Instance == null) Instance = this;
    }

    public override void Spawned()
    {
        if (Instance == null) Instance = this;
        
        // Find all existing PlayerInfo objects
        var existingPlayers = FindObjectsOfType<PlayerInfo>();
        foreach (var p in existingPlayers)
        {
            RegisterPlayer(p);
        }
    }

    public void GameStart()
    {
        if (Object.HasStateAuthority)
        {
            AssignRoles();
            StartCoroutine(GameLoop());
            Debug.Log("Game loop started.");
        }
    }

    public void RegisterPlayer(PlayerInfo player)
    {
        // Use the NetworkObject Id or a custom actor number
        int id = (int)player.Object.Id.Raw;
        players[id] = player;
        Debug.Log($"[GameManager] Registered player: {player.playerName} (ID: {id})");
    }

    public void StartVoting()
    {
        foreach (var p in players.Values)
        {
            p.StartVote();
        }
    }

    private void OnPhaseChanged()
    {
        Debug.Log($"[GameManager] Phase changed to: {currentPhase}");
        // Trigger UI updates here if needed
    }

    [Rpc(RpcSources.All, RpcTargets.StateAuthority)]
    public void RpcRegisterNightVote(int voterId, int targetId)
    {
        nightVotes[voterId] = targetId;
    }

    [Rpc(RpcSources.All, RpcTargets.StateAuthority)]
    public void RpcRegisterDayVote(int voterId, int targetId)
    {
        dayVotes[voterId] = targetId;
    }

    public void AssignRoles()
    {
        if (!Object.HasStateAuthority) return;

        List<Role> availableRoles = new List<Role>
        {
            Role.Villager,
            Role.Werewolf,
            Role.Werewolf,
            Role.Seer,
            Role.Witch,
        };

        while (availableRoles.Count < players.Count)
        {
            availableRoles.Add(Role.Villager);
        }

        ShuffleList(availableRoles);

        int i = 0;
        foreach (var playerInfo in players.Values)
        {
            Role assignedRole = availableRoles[i];
            playerInfo.RpcAssignRole(assignedRole);
            i++;
        }

        Debug.Log("Roles assigned.");
    }

    private void ShuffleList<T>(List<T> list)
    {
        System.Random rng = new System.Random();
        int n = list.Count;
        while (n > 1)
        {
            n--;
            int k = rng.Next(n + 1);
            T value = list[k];
            list[k] = list[n];
            list[n] = value;
        }
    }

    IEnumerator GameLoop()
    {
        yield return new WaitForSeconds(2f);

        while (currentPhase != GamePhase.Ended)
        {
            // NIGHT
            currentPhase = GamePhase.Night;
            RpcAnnouncePhase("Đêm bắt đầu");
            yield return new WaitForSeconds(nightDuration);

            ResolveNightVotes();
            yield return new WaitForSeconds(5f);

            if (!witchSaved && nightVictim != -1)
            {
                KillPlayer(nightVictim);
            }

            if (witchKillTarget != -1)
            {
                KillPlayer(witchKillTarget);
            }
            CheckWinCondition();

            if (currentPhase == GamePhase.Ended) break;

            // DAY
            currentPhase = GamePhase.Day;
            RpcAnnouncePhase("Ban ngày bắt đầu");
            yield return new WaitForSeconds(dayDuration);

            // VOTING
            currentPhase = GamePhase.Voting;
            RpcAnnouncePhase("Bắt đầu vote xử tử");
            StartVoting();
            yield return new WaitForSeconds(voteDuration);

            ResolveDayVote();
            CheckWinCondition();

            yield return new WaitForSeconds(5f);
        }
    }

    [Rpc(RpcSources.StateAuthority, RpcTargets.All)]
    private void RpcAnnouncePhase(string msg)
    {
        Debug.Log(msg);
    }

    [Rpc(RpcSources.StateAuthority, RpcTargets.All)]
    private void RpcAnnounceDeaths(string msg)
    {
        Debug.Log(msg);
    }

    void KillPlayer(int playerId)
    {
        if (players.TryGetValue(playerId, out PlayerInfo player))
        {
            if (player.isAlive)
            {
                player.KillPlayer();
            }
        }
    }

    void ResolveNightVotes()
    {
        if (nightVotes.Count == 0) return;

        Dictionary<int, int> count = new Dictionary<int, int>();
        foreach (var vote in nightVotes.Values)
        {
            if (vote == -1) continue;
            if (!count.ContainsKey(vote)) count[vote] = 0;
            count[vote]++;
        }

        int max = -1;
        int victimId = -1;
        foreach (var pair in count)
        {
            if (pair.Value > max)
            {
                max = pair.Value;
                victimId = pair.Key;
            }
        }

        nightVictim = victimId;
        nightVotes.Clear();
    }

    void ResolveDayVote()
    {
        if (dayVotes.Count == 0)
        {
            RpcAnnouncePhase("Không ai vote.");
            return;
        }

        Dictionary<int, int> voteCount = new Dictionary<int, int>();
        foreach (int target in dayVotes.Values)
        {
            if (target == -1) continue;
            if (!voteCount.ContainsKey(target)) voteCount[target] = 0;
            voteCount[target]++;
        }

        int maxVotes = -1;
        List<int> candidates = new List<int>();

        foreach (var kvp in voteCount)
        {
            if (kvp.Value > maxVotes)
            {
                maxVotes = kvp.Value;
                candidates.Clear();
                candidates.Add(kvp.Key);
            }
            else if (kvp.Value == maxVotes)
            {
                candidates.Add(kvp.Key);
            }
        }

        if (candidates.Count == 1)
        {
            KillPlayer(candidates[0]);
            if (players.TryGetValue(candidates[0], out PlayerInfo killed))
            {
                RpcAnnouncePhase($"Người bị xử tử: {killed.playerName}");
            }
        }
        else
        {
            RpcAnnouncePhase("Hòa phiếu. Không ai bị xử tử.");
        }

        dayVotes.Clear();
    }

    public void CheckWinCondition()
    {
        int aliveWolves = 0;
        int aliveVillagers = 0;
        int aliveLoners = 0;

        foreach (var pd in players.Values)
        {
            if (!pd.isAlive) continue;

            switch (pd.role)
            {
                case Role.Werewolf:
                    aliveWolves++;
                    break;
                case Role.SerialKiller:
                    aliveLoners++;
                    break;
                default:
                    aliveVillagers++;
                    break;
            }
        }

        int totalAlive = aliveWolves + aliveVillagers + aliveLoners;

        if (aliveLoners == 1 && totalAlive == 1)
        {
            EndGame(Role.SerialKiller);
            return;
        }

        if (aliveWolves > 0 && aliveWolves >= aliveVillagers + aliveLoners)
        {
            EndGame(Role.Werewolf);
            return;
        }

        if (aliveWolves == 0 && aliveLoners == 0)
        {
            EndGame(Role.Villager);
            return;
        }
    }

    public void EndGame(Role winningTeam)
    {
        currentPhase = GamePhase.Ended;
        string message = winningTeam.ToString() + " wins!";
        RpcShowEndGame(message);
    }

    [Rpc(RpcSources.StateAuthority, RpcTargets.All)]
    private void RpcShowEndGame(string message)
    {
        Debug.Log("GAME END: " + message);
        // Trigger End Game UI
    }
}

using System;
using System.Collections.Generic;

public enum Role
{
    None,
    Villager,
    Werewolf,
    Seer,
    Witch,
    Hunter,
    Guardian,
    Cupid,
    SerialKiller
}

public enum GamePhase
{
    Waiting,
    Day,
    Voting,
    Night,
    Ended,
    RoleReveal,
    Witch,
}

/// <summary>
/// Luật chơi thuần C#, không phụ thuộc Unity hay Fusion nên có thể test riêng.
/// </summary>
public static class WerewolfRules
{
    public const int NoTarget = -1;
    public const int MinPlayers = 4;

    /// <summary>Danh sách vai (chưa xáo) cho số người chơi: 1 sói tới 6 người, 2 sói tới 10 người, sau đó 3 sói.</summary>
    public static List<Role> BuildRoles(int playerCount)
    {
        if (playerCount < MinPlayers)
            throw new ArgumentOutOfRangeException(nameof(playerCount));

        int wolves = playerCount <= 6 ? 1 : playerCount <= 10 ? 2 : 3;

        var roles = new List<Role> { Role.Seer, Role.Witch };
        for (int i = 0; i < wolves; i++) roles.Add(Role.Werewolf);
        while (roles.Count < playerCount) roles.Add(Role.Villager);
        return roles;
    }

    public static void Shuffle<T>(IList<T> list, Random rng)
    {
        for (int n = list.Count - 1; n > 0; n--)
        {
            int k = rng.Next(n + 1);
            (list[k], list[n]) = (list[n], list[k]);
        }
    }

    /// <summary>Phiếu của sói. Hòa phiếu thì chọn ngẫu nhiên trong các mục tiêu cao phiếu nhất.</summary>
    public static int ResolveWolfVotes(IEnumerable<int> votes, Random rng)
    {
        List<int> top = TopTargets(votes);
        return top.Count == 0 ? NoTarget : top[rng.Next(top.Count)];
    }

    /// <summary>Phiếu ban ngày. Hòa phiếu hoặc không ai vote thì không ai bị treo cổ.</summary>
    public static int ResolveDayVotes(IEnumerable<int> votes)
    {
        List<int> top = TopTargets(votes);
        return top.Count == 1 ? top[0] : NoTarget;
    }

    /// <summary>Trả về phe thắng, hoặc Role.None nếu ván chưa kết thúc.</summary>
    public static Role GetWinner(IEnumerable<Role> aliveRoles)
    {
        int wolves = 0, villagers = 0, loners = 0;
        foreach (Role role in aliveRoles)
        {
            if (role == Role.Werewolf) wolves++;
            else if (role == Role.SerialKiller) loners++;
            else villagers++;
        }

        if (loners == 1 && wolves + villagers == 0) return Role.SerialKiller;
        if (wolves > 0 && wolves >= villagers + loners) return Role.Werewolf;
        if (wolves == 0 && loners == 0) return Role.Villager;
        return Role.None;
    }

    private static List<int> TopTargets(IEnumerable<int> votes)
    {
        var count = new Dictionary<int, int>();
        int max = 0;
        foreach (int target in votes)
        {
            if (target == NoTarget) continue;
            count.TryGetValue(target, out int c);
            count[target] = ++c;
            if (c > max) max = c;
        }

        var top = new List<int>();
        foreach (var pair in count)
            if (pair.Value == max) top.Add(pair.Key);
        return top;
    }
}

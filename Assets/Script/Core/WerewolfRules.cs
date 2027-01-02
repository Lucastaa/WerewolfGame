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
    SerialKiller,
    Cursed,
    Tanner,
    AuraSeer,
    Detective,
    AlphaWolf,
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
/// Dựa theo board game Ultimate Werewolf (Bézier Games).
/// </summary>
public static class WerewolfRules
{
    public const int NoTarget = -1;
    public const int MinPlayers = 5;

    /// <summary>
    /// Danh sách vai (chưa xáo) cho số người chơi. 1 sói tới 8 người, 2 sói tới 11 người, sau đó 3 sói.
    /// Các vai đặc biệt được thêm dần để hai phe không lệch nhau quá.
    /// </summary>
    public static List<Role> BuildRoles(int playerCount)
    {
        if (playerCount < MinPlayers)
            throw new ArgumentOutOfRangeException(nameof(playerCount));

        var roles = new List<Role> { Role.Werewolf, Role.Seer, Role.Cursed };
        if (playerCount >= 6) { roles.Add(Role.Witch); roles.Add(Role.Tanner); }
        if (playerCount >= 8) roles.Add(Role.Guardian);
        // Sói đầu đàn chỉ dùng được khả năng khi đồng bọn bị treo cổ, nên cần ít nhất 2 sói
        if (playerCount >= 9) { roles.Add(Role.AlphaWolf); roles.Add(Role.AuraSeer); }
        if (playerCount >= 10) roles.Add(Role.Detective);
        if (playerCount >= 12) roles.Add(Role.Werewolf);

        while (roles.Count < playerCount) roles.Add(Role.Villager);
        return roles;
    }

    public static bool IsWolf(Role role) => role == Role.Werewolf || role == Role.AlphaWolf;

    /// <summary>Thầy bói (Aura Seer) chỉ nhận ra người có vai khác Dân làng thường và Ma sói thường.</summary>
    public static bool HasAura(Role role) => role != Role.Villager && role != Role.Werewolf;

    public static void Shuffle<T>(IList<T> list, Random rng)
    {
        for (int n = list.Count - 1; n > 0; n--)
        {
            int k = rng.Next(n + 1);
            (list[k], list[n]) = (list[n], list[k]);
        }
    }

    /// <summary>Cả bầy phải chọn cùng một người, nếu không thì đêm đó không ai bị cắn.</summary>
    public static int ResolveWolfVotes(IEnumerable<int> votes)
    {
        int target = NoTarget;
        foreach (int vote in votes)
        {
            if (vote == NoTarget) continue;
            if (target != NoTarget && vote != target) return NoTarget;
            target = vote;
        }
        return target;
    }

    /// <summary>Chỉ treo cổ khi hơn một nửa số người còn sống cùng chọn một người.</summary>
    public static int ResolveDayVotes(IEnumerable<int> votes, int aliveCount)
    {
        var count = new Dictionary<int, int>();
        foreach (int target in votes)
        {
            if (target == NoTarget) continue;
            count.TryGetValue(target, out int c);
            count[target] = ++c;
            if (c * 2 > aliveCount) return target;
        }
        return NoTarget;
    }

    /// <summary>Trả về phe thắng, hoặc Role.None nếu ván chưa kết thúc.</summary>
    public static Role GetWinner(IEnumerable<Role> aliveRoles)
    {
        int wolves = 0, villagers = 0, loners = 0;
        foreach (Role role in aliveRoles)
        {
            if (IsWolf(role)) wolves++;
            else if (role == Role.SerialKiller) loners++;
            else villagers++;
        }

        if (loners == 1 && wolves + villagers == 0) return Role.SerialKiller;
        if (wolves > 0 && wolves >= villagers + loners) return Role.Werewolf;
        if (wolves == 0 && loners == 0) return Role.Villager;
        return Role.None;
    }
}

using System.Collections.Generic;
using System.Linq;

namespace RiftArena.Models.Services;

/// <summary>A team's place in the table. Teams that are still tied share a position.</summary>
public record Standing(int Position, string Tag, int Played, int Won, int Lost)
{
    // One point per win.
    public int Points => Won;
}

/// <summary>
/// Ranks the teams of a round robin by points, then by wins in the matches among the tied teams, then
/// by how far each got in the playoff. Playoff matches don't count as played, won or lost.
/// </summary>
public static class StandingsCalculator
{
    public static List<Standing> Calculate(IReadOnlyCollection<Match> matches)
    {
        var regular = matches.Where(m => !m.IsPlayoff).ToList();
        var playoffs = matches.Where(m => m.IsPlayoff).ToList();
        var teams = regular.SelectMany(m => new[] { m.TeamATag, m.TeamBTag }).Distinct().ToList();

        var standings = new List<Standing>();
        var groups = teams
            .GroupBy(t => Wins(t, regular))
            .OrderByDescending(g => g.Key)
            .SelectMany(g => SplitByHeadToHead(g.ToList(), regular))
            .SelectMany(g => SplitByPlayoff(g, playoffs));

        foreach (var group in groups)
        {
            var position = standings.Count + 1;
            standings.AddRange(group.Order().Select(t =>
                new Standing(position, t, Wins(t, regular) + Losses(t, regular), Wins(t, regular), Losses(t, regular))));
        }

        return standings;
    }

    private static IEnumerable<List<string>> SplitByHeadToHead(List<string> tied, List<Match> regular)
    {
        var among = regular.Where(m => tied.Contains(m.TeamATag) && tied.Contains(m.TeamBTag)).ToList();
        var groups = tied.GroupBy(t => Wins(t, among)).OrderByDescending(g => g.Key).Select(g => g.ToList()).ToList();

        // Teams that split off are compared again with only each other, until nothing changes.
        return groups.Count == 1 ? groups : groups.SelectMany(g => SplitByHeadToHead(g, regular));
    }

    // The playoff is a knockout: the later a team lost, the higher it ranks. Not having lost ranks highest.
    private static IEnumerable<List<string>> SplitByPlayoff(List<string> tied, List<Match> playoffs) =>
        tied.GroupBy(t => playoffs.FirstOrDefault(m => LoserTag(m) == t)?.Round ?? int.MaxValue)
            .OrderByDescending(g => g.Key)
            .Select(g => g.ToList());

    private static int Wins(string tag, List<Match> matches) => matches.Count(m => WinnerTag(m) == tag);

    private static int Losses(string tag, List<Match> matches) => matches.Count(m => LoserTag(m) == tag);

    private static string WinnerTag(Match m) => m.Winner switch
    {
        MatchSide.A => m.TeamATag,
        MatchSide.B => m.TeamBTag,
        _ => null,
    };

    private static string LoserTag(Match m) => m.Winner switch
    {
        MatchSide.A => m.TeamBTag,
        MatchSide.B => m.TeamATag,
        _ => null,
    };
}

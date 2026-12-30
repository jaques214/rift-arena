using System.Collections.Generic;
using System.Linq;

namespace RiftArena.Models.Services;

/// <summary>Pairs teams so that each one meets every other exactly once.</summary>
public static class RoundRobinScheduler
{
    /// <summary>
    /// Uses the circle method: the first team stays put while the others rotate one place each round.
    /// With an odd number of teams, the one drawn against the empty place rests that round.
    /// </summary>
    public static List<(int Round, T A, T B)> Schedule<T>(IReadOnlyList<T> teams)
    {
        var places = Enumerable.Range(0, teams.Count).ToList();
        if (places.Count % 2 != 0)
            places.Add(-1);

        var matches = new List<(int, T, T)>();
        for (var round = 1; round < places.Count; round++)
        {
            for (var i = 0; i < places.Count / 2; i++)
            {
                var (a, b) = (places[i], places[places.Count - 1 - i]);
                if (a >= 0 && b >= 0)
                    matches.Add((round, teams[a], teams[b]));
            }

            var last = places[^1];
            places.RemoveAt(places.Count - 1);
            places.Insert(1, last);
        }

        return matches;
    }
}

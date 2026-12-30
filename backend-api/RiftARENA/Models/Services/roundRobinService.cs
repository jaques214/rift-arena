using System.Collections.Generic;
using System.Linq;
using Microsoft.EntityFrameworkCore;
using RiftArena.Helpers;
using RiftArena.Models.Contexts;

namespace RiftArena.Models.Services;

public interface IRoundRobinService
{
    List<Match> GetMatches(int tournamentId);
    List<Standing> GetStandings(int tournamentId);
    void SetResult(int tournamentId, int matchId, MatchSide winner, string userNickname);
    Tournament Finish(int tournamentId, string userNickname);
}

/// <summary>Results, standings and the end of round robin tournaments. TournamentService starts them.</summary>
public class RoundRobinService(RiftArenaContext context) : IRoundRobinService
{
    public const int MinTeams = 3;

    /// <summary>The matches of a tournament about to start: every team against every other, once.</summary>
    public static List<Match> CreateMatches(IEnumerable<Team> teams) =>
        RoundRobinScheduler.Schedule(teams.OrderBy(t => t.TeamId).ToList())
            .Select(m => NewMatch(m.Round, m.A, m.B))
            .ToList();

    public List<Match> GetMatches(int tournamentId) =>
        context.Matches
            .Where(m => m.TournamentId == tournamentId)
            .OrderBy(m => m.Round).ThenBy(m => m.MatchId)
            .ToList();

    public List<Standing> GetStandings(int tournamentId) => StandingsCalculator.Calculate(GetMatches(tournamentId));

    /// <summary>Records or corrects who won a match.</summary>
    public void SetResult(int tournamentId, int matchId, MatchSide winner, string userNickname)
    {
        var tournament = GetRunning(tournamentId, userNickname);
        var matches = GetMatches(tournamentId);
        var match = matches.SingleOrDefault(m => m.MatchId == matchId)
            ?? throw new AppException("Match not found.");

        if (match.Winner == winner)
            return;

        match.Winner = winner;
        // Playoff rounds are drawn from the results before them, so a correction makes later ones void.
        context.Matches.RemoveRange(matches.Where(m => m.IsPlayoff && m.Round > match.Round));

        Touch(tournament);
        context.SaveChanges();
    }

    /// <summary>
    /// Closes the tournament if it has a winner. If teams are tied for first, adds a playoff round
    /// between them instead and leaves the tournament online.
    /// </summary>
    public Tournament Finish(int tournamentId, string userNickname)
    {
        var tournament = GetRunning(tournamentId, userNickname);
        var matches = GetMatches(tournamentId);

        var missing = matches.Count(m => m.Winner == null);
        if (missing > 0)
            throw new AppException($"Every match needs a result before the tournament can finish; {missing} missing.");

        var teams = tournament.Stages.ToDictionary(t => t.TeamId);
        var idByTag = matches
            .SelectMany(m => new[] { (Tag: m.TeamATag, Id: m.TeamAId), (Tag: m.TeamBTag, Id: m.TeamBId) })
            .DistinctBy(t => t.Tag)
            .ToDictionary(t => t.Tag, t => t.Id.Value);
        var standings = StandingsCalculator.Calculate(matches);
        var leaders = standings.Where(s => s.Position == 1).Select(s => teams[idByTag[s.Tag]]).ToList();

        if (leaders.Count > 1)
            AddPlayoffRound(tournament, matches, leaders);
        else
            Close(tournament, matches, standings.Select(s => (teams[idByTag[s.Tag]], s.Position)));

        Touch(tournament);
        context.SaveChanges();
        return tournament;
    }

    private void AddPlayoffRound(Tournament tournament, List<Match> matches, List<Team> leaders)
    {
        var round = matches.Max(m => m.Round) + 1;
        // With an odd number the last team rests, so those that have played fewest playoffs come first.
        var ordered = leaders
            .OrderBy(t => matches.Count(m => m.IsPlayoff && (m.TeamAId == t.TeamId || m.TeamBId == t.TeamId)))
            .ThenBy(t => t.TeamId)
            .ToList();

        for (var i = 0; i + 1 < ordered.Count; i += 2)
        {
            var match = NewMatch(round, ordered[i], ordered[i + 1]);
            match.IsPlayoff = true;
            match.TournamentId = tournament.TournamentId;
            context.Matches.Add(match);
        }
    }

    private void Close(Tournament tournament, List<Match> matches, IEnumerable<(Team Team, int Position)> placements)
    {
        foreach (var (team, position) in placements)
        {
            var won = matches.Count(m => (m.Winner == MatchSide.A ? m.TeamAId : m.TeamBId) == team.TeamId);
            var lost = matches.Count(m => (m.Winner == MatchSide.A ? m.TeamBId : m.TeamAId) == team.TeamId);
            team.Wins += won;
            team.Defeats += lost;
            team.GamesPlayed += won + lost;

            if (position == 1)
            {
                team.TournamentsWon++;
                tournament.FinalWinner = team.Tag;
            }

            context.TeamTournaments.Add(new TeamTournament
            {
                TeamId = team.TeamId,
                TournamentId = tournament.TournamentId,
                Position = position,
            });
        }

        tournament.State = Status.Closed;
    }

    private Tournament GetRunning(int tournamentId, string userNickname)
    {
        var tournament = context.Tournaments.Find(tournamentId)
            ?? throw new AppException("Tournament not found.");

        if (tournament.CreatorNickname != userNickname)
            throw new AppException("User logged in is not the tournament creator.");

        if (tournament.Format != TournamentFormat.RoundRobin)
            throw new AppException("This is not a round robin tournament.");

        if (tournament.State != Status.Online)
            throw new AppException("The tournament is not running.");

        return tournament;
    }

    // Saves the tournament's row even if only its matches changed. Its version then changes too, so a
    // result saved while the tournament is being finished makes one of the two requests fail.
    private void Touch(Tournament tournament) =>
        context.Entry(tournament).Property(t => t.State).IsModified = true;

    private static Match NewMatch(int round, Team a, Team b) => new()
    {
        Round = round,
        TeamAId = a.TeamId,
        TeamAName = a.Name,
        TeamATag = a.Tag,
        TeamBId = b.TeamId,
        TeamBName = b.Name,
        TeamBTag = b.Tag,
    };
}

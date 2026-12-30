using System;
using System.Collections.Generic;
using System.Linq;

namespace RiftArena.Models;

// What the API returns for users, teams, tournaments and invites. Controllers never return the
// entities themselves: serializing them let lazy loading walk the whole object graph, which put every
// user's email (and every pending invite) in anonymous responses such as GET api/Users and api/Teams.
// Each response names the fields it shows and cuts the graph at a fixed depth.
// JSON property names are the same camelCase ones the entities serialized to.

/// <summary>A linked Riot account as anyone may see it.</summary>
public record LinkedAccountResponse(
    string GameName,
    string TagLine,
    string Username,
    int ProfileIconID,
    long SummonerLevel,
    string Rank,
    string Region,
    bool Validated,
    int? VerificationIconId)
{
    public static LinkedAccountResponse From(LinkedAccount a) => a == null
        ? null
        : new(a.GameName, a.TagLine, a.Username, a.ProfileIconID, a.SummonerLevel, a.Rank, a.Region, a.Validated,
            a.Validated ? null : a.VerificationIconId);
}

/// <summary>A user's public profile: no email, no invites.</summary>
public record UserResponse(
    int UserID,
    string Nickname,
    string ContaRiot,
    int NumVitoriasTotal,
    LinkedAccountResponse LinkedAccount,
    string TeamTag,
    string Poster)
{
    public static UserResponse From(User u) => u == null
        ? null
        : new(u.UserID, u.Nickname, u.ContaRiot, u.NumVitoriasTotal, LinkedAccountResponse.From(u.LinkedAccount), u.TeamTag, u.Poster);
}

/// <summary>The logged-in user's own account: the public profile plus their email.</summary>
public record CurrentUserResponse(
    int UserID,
    string Nickname,
    string Email,
    string ContaRiot,
    int NumVitoriasTotal,
    LinkedAccountResponse LinkedAccount,
    string TeamTag,
    string Poster)
{
    public static CurrentUserResponse From(User u) => u == null
        ? null
        : new(u.UserID, u.Nickname, u.Email, u.ContaRiot, u.NumVitoriasTotal, LinkedAccountResponse.From(u.LinkedAccount), u.TeamTag, u.Poster);
}

/// <summary>A team without its members, where it appears inside another response.</summary>
public record TeamSummaryResponse(
    int TeamId,
    string Name,
    string Tag,
    string TeamLeader,
    string Rank,
    int NumberMembers,
    int Wins,
    int Defeats,
    int GamesPlayed,
    int TournamentsWon,
    string Poster)
{
    public static TeamSummaryResponse From(Team t) => t == null
        ? null
        : new(t.TeamId, t.Name, t.Tag, t.TeamLeader, t.Rank, t.NumberMembers, t.Wins, t.Defeats, t.GamesPlayed, t.TournamentsWon, t.Poster);
}

/// <summary>A team with its members' public profiles.</summary>
public record TeamResponse(
    int TeamId,
    string Name,
    string Tag,
    string TeamLeader,
    string Rank,
    int NumberMembers,
    int Wins,
    int Defeats,
    int GamesPlayed,
    int TournamentsWon,
    string Poster,
    List<UserResponse> Members)
{
    public static TeamResponse From(Team t) => t == null
        ? null
        : new(t.TeamId, t.Name, t.Tag, t.TeamLeader, t.Rank, t.NumberMembers, t.Wins, t.Defeats, t.GamesPlayed, t.TournamentsWon, t.Poster,
            t.Members?.Select(UserResponse.From).ToList() ?? []);
}

/// <summary>A tournament with the teams that joined it.</summary>
public record TournamentResponse(
    int TournamentId,
    string Name,
    string Description,
    string Rank,
    string Region,
    DateTime Date,
    float Prize,
    string Poster,
    Status State,
    TournamentFormat Format,
    string Stage,
    int NumberOfTeams,
    int MaxTeams,
    string FinalWinner,
    string CreatorNickname,
    List<TeamSummaryResponse> Stages)
{
    public static TournamentResponse From(Tournament t) => t == null
        ? null
        : new(t.TournamentId, t.Name, t.Description, t.Rank, t.Region, t.Date, t.Prize, t.Poster, t.State, t.Format, t.Stage,
            t.NumberOfTeams, t.MaxTeams, t.FinalWinner, t.CreatorNickname,
            t.Stages?.Select(TeamSummaryResponse.From).ToList() ?? []);
}

/// <summary>A team's invite, as the invited player sees it.</summary>
public record InviteResponse(int RequestId, bool Accepted, TeamSummaryResponse Team)
{
    public static InviteResponse From(Request r) => r == null
        ? null
        : new(r.RequestId, r.Accepted, TeamSummaryResponse.From(r.Team));
}

/// <summary>Where a team finished in a tournament.</summary>
public record TeamPlacementResponse(int Id, int TeamId, int TournamentId, int Position, TeamSummaryResponse Team)
{
    public static TeamPlacementResponse From(TeamTournament p) => p == null
        ? null
        : new(p.Id, p.TeamId, p.TournamentId, p.Position, TeamSummaryResponse.From(p.Team));
}

/// <summary>A team as a match names it. The ID is null if the team has since been deleted.</summary>
public record MatchTeamResponse(int? TeamId, string Name, string Tag);

/// <summary>A round robin match. Winner is null until it is played.</summary>
public record MatchResponse(int MatchId, int Round, bool IsPlayoff, MatchTeamResponse TeamA, MatchTeamResponse TeamB, MatchSide? Winner)
{
    public static MatchResponse From(Match m) => new(m.MatchId, m.Round, m.IsPlayoff,
        new(m.TeamAId, m.TeamAName, m.TeamATag), new(m.TeamBId, m.TeamBName, m.TeamBTag), m.Winner);
}

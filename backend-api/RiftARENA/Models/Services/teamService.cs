using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using System;
using System.Collections.Generic;
using System.Linq;
using RiftArena.Models;
using RiftArena.Models.Contexts;
using RiftArena.Helpers;

namespace RiftArena.Models.Services;

public interface ITeamService
{
    Team CreateTeam(CreateTeamRequest request, string userID);
    IEnumerable<Team> GetAll();
    Team GetByID(int id);
    Team UpdateTeam(Team team, string userID);
    void DeleteTeam(string userID);
    void LeaveTeam(string UserID, User user);
    void AddMember(string nickname, int id);
    void RemoveMember(string nickname, string userID);
    Team GetByTag(string Tag);
    double getTeamWinRate(string tag);
}

public class TeamServices : ITeamService
{
    private RiftArenaContext _context;

    private readonly IImageStore _images;

    public TeamServices(RiftArenaContext context, IImageStore images)
    {
        _context = context;
        _images = images;
    }

    /// <summary>
    /// Método que retorna todas as equipas existentes
    /// </summary>
    /// <returns>Todas as equipas existentes</returns>
    public IEnumerable<Team> GetAll()
    {
        return _context.Teams.ToList();
    }

    /// <summary>
    /// Método que retorna o WinRate de uma dada equipa
    /// </summary>
    /// <returns>Winrate da equipa</returns>
    public double getTeamWinRate(string tag)
    {
        var team = GetByTag(tag);

        double winRate = team.Wins / team.Defeats;

        return winRate;
    }

    /// <summary>
    /// Método que retorna uma equipa através de um ID
    /// </summary>
    /// <param name="id">ID da equipa a retornar</param>
    /// <returns>Equipa com ID fornecido</returns>
    public Team GetByID(int id)
    {
        return _context.Teams.Find(id);
    }

    /// <summary>
    /// Método que retorna uma equipa através de uma tag
    /// </summary>
    /// <param name="tag">tag da equipa a retornar</param>
    /// <returns>Equipa com tag fornecido</returns>
    public Team GetByTag(string Tag)
    {
        return _context.Teams.SingleOrDefault(x => x.Tag == Tag);
    }

    /// <summary>
    /// Método que permite a criação de uma equipa
    /// </summary>
    /// <param name="request">Nome, tag e poster da equipa a ser criada</param>
    /// <param name="userID">Nickname do utilizador logado, que fica team leader</param>
    /// <returns>Equipa criada</returns>
    /// <exception cref="AppException">Exceção caso a equipa a criar falhe nas validações</exception>
    public Team CreateTeam(CreateTeamRequest request, string userID)
    {
        var team = new Team
        {
            Name = request.Name?.Trim(),
            Tag = request.Tag,
            Poster = request.Poster,
            Members = new List<User>(),
        };
        var leader = _context.Users.SingleOrDefault(x => x.Nickname == userID)
            ?? throw new AppException("User not found.");

        if (leader.TeamTag != null)
            throw new AppException("Already has a team");

        if (leader.LinkedAccount == null)
            throw new AppException("Linked Account is required");

        // The team's rank and region come from this account, so it must be the player's own.
        if (!leader.LinkedAccount.Validated)
            throw new AppException("Verify your Riot account before creating a team.");

        if (string.IsNullOrWhiteSpace(team.Name))
            throw new AppException("Team name is required");

        if (_context.Teams.Any(x => x.Name == team.Name))
            throw new AppException("Team name \"" + team.Name + "\" is already taken");

        if (string.IsNullOrWhiteSpace(team.Tag))
            throw new AppException("Team tag is required");

        if (team.Tag.Length != 3)
            throw new AppException("TAG should contain only 3 letters");

        if (_context.Teams.Any(x => x.Tag == team.Tag))
            throw new AppException("Team tag \"" + team.Tag + "\" is already taken");

        if (_context.Teams.Any(x => x.TeamLeader == leader.Nickname))
            throw new AppException("You already lead a team.");

        if (team.Poster != null)
            team.Poster = _images.RequireExisting(team.Poster);


        team.TeamLeader = leader.Nickname;
        team.Members.Add(leader);
        team.Defeats = 0;
        team.Wins = 0;
        team.TournamentsWon = 0;
        team.GamesPlayed = 0;
        team.NumberMembers = 1;
        team.Rank = leader.LinkedAccount.Rank;


        _context.Teams.Add(team);

        leader.TeamTag = team.Tag;
        _context.Users.Update(leader);

        _context.SaveChanges();

        return GetByID(team.TeamId);
    }

    /// <summary>
    /// Método que permite a edição de uma equipa
    /// </summary>
    /// <param name="team">Equipa com as edições feitas</param>
    /// <returns>Equipa editada</returns>
    /// <exception cref="AppException">Exceção caso a equipa a editar falhe nas validações</exception>
    public Team UpdateTeam(Team team, string userID)
    {
        var teamSer = _context.Teams.FirstOrDefault(x => x.TeamLeader == userID);
        if (teamSer == null)
            throw new AppException("Team not found!");


        if (team.Name != teamSer.Name && team.Name != null)
        {
            if (_context.Teams.Any(x => x.Name == team.Name))
                throw new AppException("Team name " + team.Name + " is already taken");
            else
                teamSer.Name = team.Name;
        }

        if (team.Tag != teamSer.Tag && team.Tag != null)
        {
            if (_context.Teams.Any(x => x.Tag == team.Tag))
                throw new AppException("Team tag " + team.Tag + " is already taken");
            else
                teamSer.Tag = team.Tag;
        }

        var oldPoster = teamSer.Poster;
        if (team.Poster != teamSer.Poster && team.Poster != null)
        {
            teamSer.Poster = _images.RequireExisting(team.Poster);
        }

        // Members find their team by its tag. Use the team's tag after the edit: the request's is null
        // when the tag isn't being changed, which used to detach every member from the team.
        foreach (var member in teamSer.Members)
        {
            member.TeamTag = teamSer.Tag;
        }

        // Running tournaments show the team's current name and tag; closed ones keep those it played under.
        foreach (var match in _context.Matches.Where(m => m.Tournament.State == Status.Online
                     && (m.TeamAId == teamSer.TeamId || m.TeamBId == teamSer.TeamId)))
        {
            if (match.TeamAId == teamSer.TeamId)
                (match.TeamAName, match.TeamATag) = (teamSer.Name, teamSer.Tag);
            else
                (match.TeamBName, match.TeamBTag) = (teamSer.Name, teamSer.Tag);
        }

        _context.Teams.Update(teamSer);
        _context.SaveChanges();

        if (teamSer.Poster != oldPoster)
            _images.DeleteIfUnused(oldPoster);

        return GetByID(teamSer.TeamId);
    }

    /// <summary>
    /// Método que permite a eliminação de uma equipa
    /// </summary>
    public void DeleteTeam(string userID)
    {
        var team = _context.Teams.SingleOrDefault(x => x.TeamLeader == userID)
            ?? throw new AppException("Only a team leader can delete their team.");

        var playing = team.Tournament.FirstOrDefault(t => t.State == Status.Online);
        if (playing != null)
            throw new AppException($"Your team is playing in {playing.Name}; it can't be deleted until the tournament ends.");

        // Free the team's place in tournaments that haven't started yet.
        foreach (var tournament in team.Tournament.Where(t => t.State is Status.Published or Status.NotPublished).ToList())
        {
            tournament.Stages.Remove(team);
            tournament.NumberOfTeams = tournament.Stages.Count;
        }

        // Closed tournaments keep the team's matches, which hold its name and tag, but not the link to it.
        foreach (var match in _context.Matches.Where(m => m.TeamAId == team.TeamId || m.TeamBId == team.TeamId))
        {
            if (match.TeamAId == team.TeamId)
                match.TeamAId = null;
            else
                match.TeamBId = null;
        }
        _context.TeamTournaments.RemoveRange(_context.TeamTournaments.Where(p => p.TeamId == team.TeamId));

        // Pending invites point at the team, and the database won't delete a team they still reference.
        _context.Requests.RemoveRange(_context.Requests.Where(r => r.Team.TeamId == team.TeamId));

        for (int i = 0; i < team.Members.Count; i++)
        {
            team.Members[i].TeamTag = null;
            _context.Users.Update(team.Members[i]);
        }

        _context.Teams.Remove(team);
        _context.SaveChanges();

        _images.DeleteIfUnused(team.Poster);
    }

    /// <summary>
    /// Método que permite a adição de um membro a uma equipa
    /// </summary>
    /// <param name="user">User que será adicionado</param>
    /// <exception cref="AppException">Exceção caso a equipa não exista ou esteja cheia</exception>
    // Only reached by accepting a team's invite (UsersController.AcceptRequests); there is no endpoint
    // that adds a player to a team directly.
    public void AddMember(string nickname, int id)
    {
        var user = _context.Users.SingleOrDefault(x => x.Nickname == nickname)
            ?? throw new AppException("User not found.");
        var TeamTemp = _context.Teams.Find(id)
            ?? throw new AppException("Team not found.");
        var teamLeader = _context.Users.SingleOrDefault(x => x.Nickname == TeamTemp.TeamLeader);

        if (user.TeamTag != null)
        {
            throw new AppException("You are already in a team. Leave it first.");
        }

        if (TeamTemp.Members.Count >= TeamTemp.MAX_MEMBERS)
        {
            throw new AppException("Team full");
        }

        if (user.LinkedAccount == null)
        {
            throw new AppException("Linked Account is required");
        }

        if (!user.LinkedAccount.Validated)
        {
            throw new AppException("Verify your Riot account before joining a team.");
        }

        if (user.LinkedAccount.Region != teamLeader?.LinkedAccount?.Region)
        {
            throw new AppException("User region does not match team leader region");
        }

        user.TeamTag = TeamTemp.Tag;
        TeamTemp.Members.Add(user);
        TeamTemp.NumberMembers++;
        TeamTemp.Rank = GetRankMean(TeamTemp.TeamId);

        _context.Teams.Update(TeamTemp);
        _context.SaveChanges();
    }

    /// <summary>
    /// Método que permite a remoção de um membro a uma equipa
    /// </summary>
    /// <param name="id">ID da equipa que o user será removido</param>
    /// <param name="user">User que será removido</param>
    /// <exception cref="AppException">Exceção caso a equipa não exista ou o user a ser removido seja o team leader</exception>
    public void RemoveMember(string nickname, string userID)
    {
        var user = _context.Users.SingleOrDefault(x => x.Nickname == nickname)
            ?? throw new AppException("User not found.");
        var TeamTemp = _context.Teams.SingleOrDefault(x => x.TeamLeader == userID);
        if (TeamTemp == null)
        {
            throw new AppException("Only a team leader can remove members.");
        }
        else
        {
            if (TeamTemp.TeamLeader.Equals(user.Nickname))
            {
                throw new AppException("Team leader cannot be removed");
            }
            else if (!TeamTemp.Members.Contains(user))
            {
                throw new AppException($"{user.Nickname} is not a member of your team.");
            }
            else
            {
                user.TeamTag = null;
                TeamTemp.Members.Remove(user);
                TeamTemp.NumberMembers--;
                TeamTemp.Rank = GetRankMean(TeamTemp.TeamId);
            }
        }

        _context.Teams.Update(TeamTemp);
        _context.SaveChanges();
    }

    /// <summary>
    /// Método que permite que um utilizador saia da sua equipa.
    /// </summary>
    /// <param name="UserID">User logado que pretende sair da equipa</param>
    /// <param name="user">Nickname do utilizador a substituir caso seja o teamLeader a sair.</param>
    public void LeaveTeam(string UserID, User user)
    {
        var userTemp = _context.Users.SingleOrDefault(x => x.Nickname == UserID)
            ?? throw new AppException("User not found.");
        var TeamTemp = (userTemp.TeamTag == null ? null : GetByTag(userTemp.TeamTag))
            ?? throw new AppException("You are not in a team.");


        if (TeamTemp.TeamLeader == userTemp.Nickname)
        {
            var substituteNickname = user?.Nickname;
            if (substituteNickname == null || substituteNickname == userTemp.Nickname)
            {
                throw new AppException("Team leader cannot leave without naming another member as the new leader.");
            }

            var userSubstitute = _context.Users.SingleOrDefault(x => x.Nickname == substituteNickname);
            if (userSubstitute != null && TeamTemp.Members.Contains(userSubstitute))
            {
                userTemp.TeamTag = null;
                TeamTemp.Members.Remove(userTemp);
                TeamTemp.NumberMembers--;
                TeamTemp.TeamLeader = userSubstitute.Nickname;
            }
            else
            {
                throw new AppException("The substituted does not belong to the team.");
            }
        }
        else
        {
            userTemp.TeamTag = null;
            TeamTemp.Members.Remove(userTemp);
            TeamTemp.NumberMembers--;
        }

        _context.Teams.Update(TeamTemp);
        _context.SaveChanges();
    }


    /// Método que permite calcular a média de rank da equipa
    /// </summary>
    /// <param name="id">Id da equipa a calcular a média de rank</param>
    /// <returns>Rank médio</returns>
    public string GetRankMean(int id)
    {
        var TeamTemp = GetByID(id);

        // Unranked members (and any unknown value) don't pull the average down.
        var tiers = TeamTemp.Members
            .Select(m => Array.IndexOf(RankOrder, m.LinkedAccount?.Rank))
            .Where(i => i >= 0)
            .ToList();

        if (tiers.Count == 0)
        {
            return RiotAccountService.Unranked;
        }

        return RankOrder[tiers.Sum() / tiers.Count];
    }

    // Solo/Duo tiers from lowest to highest.
    private static readonly string[] RankOrder =
    [
        "IRON", "BRONZE", "SILVER", "GOLD", "PLATINUM", "EMERALD",
        "DIAMOND", "MASTER", "GRANDMASTER", "CHALLENGER",
    ];
}
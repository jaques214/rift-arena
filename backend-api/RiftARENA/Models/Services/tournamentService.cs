using RiftArena.Helpers;
using RiftArena.Models.Contexts;
using System.Collections.Generic;
using System.Linq;
using System;

namespace RiftArena.Models.Services;

public interface ITournamentService
{
    Tournament CreateTournament(CreateTournamentRequest request, string userID);
    IEnumerable<Tournament> GetAll();
    IEnumerable<Tournament> GetAllUserTournaments(string userID);
    Tournament GetById(int id);
    Tournament UpdateTournament(int id, UpdateTournamentRequest tournament, string userID);
    void DeleteTournament(int id, string userID);
    void PublishTournament(int id, string userID);
    void AddTeam(int id, string userNickname);
    Tournament StartTournament(int tournamentId, string userID);
    // Tournament NextStage(List<string> nextTeams, int id);
    List<TeamTournament> GetTeamsAndStageByTournament(int id);
}

public class TournamentService : ITournamentService
{
    private RiftArenaContext _context;
    private readonly ITeamService _teamService;
    private readonly IImageStore _images;

    public TournamentService(RiftArenaContext context, ITeamService teamService, IImageStore images)
    {
        _context = context;
        _teamService = teamService;
        _images = images;
    }

    /// <summary>
    /// Método que retorna o torneio existente com o nome especificado
    /// </summary>
    /// <returns>O torneio com x nome</returns>
    public Tournament GetByTournamentName(string name)
    {
        return _context.Tournaments.SingleOrDefault(x => x.Name == name);
    }

    /// <summary>
    /// Método que permite ao criador iniciar um torneio publicado: com 2, 4, 8 ou 16 equipas
    /// em eliminação direta, ou com 3 ou mais em round robin.
    /// </summary>
    /// <param name="tournamentId">ID do torneio a iniciar</param>
    /// <param name="userID">Nickname do utilizador logado</param>
    /// <returns>Torneio iniciado</returns>
    /// <exception cref="AppException">Exceção caso o torneio a criar falhe nas validações</exception>
    public Tournament StartTournament(int tournamentId, string userID)
    {
        var tournamentTemp = GetById(tournamentId)
            ?? throw new AppException("Tournament not found.");

        if (tournamentTemp.CreatorNickname != userID)
        {
            throw new AppException("User logged in is not the tournament creator.");
        }

        if (tournamentTemp.State != Status.Published)
        {
            throw new AppException(tournamentTemp.State == Status.NotPublished
                ? "Tournament not published yet."
                : "Tournament has already started or ended.");
        }

        // The teams that joined, not the stored counter, decide the bracket.
        var teamCount = tournamentTemp.Stages.Count;

        if (teamCount == 0)
        {
            throw new AppException("No Team has joined the Tournament");
        }

        if (teamCount > tournamentTemp.MaxTeams)
        {
            throw new AppException("Tournament has more teams than it allows.");
        }

        // The tournament stays published if it can't start, so more teams can still join.
        if (tournamentTemp.Format == TournamentFormat.RoundRobin)
        {
            if (teamCount < RoundRobinService.MinTeams)
            {
                throw new AppException($"A round robin needs at least {RoundRobinService.MinTeams} teams to start; it has {teamCount}.");
            }

            tournamentTemp.Matches.AddRange(RoundRobinService.CreateMatches(tournamentTemp.Stages));
        }
        // Single elimination needs a full bracket.
        else if (teamCount is not (2 or 4 or 8 or 16))
        {
            throw new AppException($"A tournament needs 2, 4, 8 or 16 teams to start; it has {teamCount}.");
        }
        else
        {
            // Stage is the number of teams still in: "8", then "4", "2" and "1" (the winner).
            tournamentTemp.Stage = teamCount.ToString();
        }

        tournamentTemp.State = Status.Online;
        tournamentTemp.NumberOfTeams = teamCount;

        _context.Tournaments.Update(tournamentTemp);
        _context.SaveChanges();

        return tournamentTemp;
    }

    /// <summary>
    /// Método que permite passar para a próxima fase do torneio enviando as equipas que passaram
    /// equipas enviadas na lista nexTeams já vêm pela ordem que são selecionadas como vencedoras
    /// logo a equipa da primeira posição sabe que irá jogar com a equipa da segunda posição
    /// </summary>
    /// <param name="tournament">Torneio a serem atualizadas as brackets</param>
    /// <returns>Lista de equipas atualizadas</returns>
    /// <exception cref="AppException">Exceção caso o torneio a criar falhe nas validações</exception>
    private void NextStage(List<string> nextTeams, Tournament tournament)
    {
        //passar isto para enum na classe Tournament
        //Testar
        string[] v4Temp = new string[] { "4", "2", "1" };
        string[] v8Temp = new string[] { "8", "4", "2", "1" };
        string[] v16Temp = new string[] { "16", "8", "4", "2", "1" };

        //var tournament = GetById(id);

        // if (tournament.State != Status.Online)
        // {
        //     throw new AppException("Not able to continue.");
        // }

        List<Team> nextTeamsTemp = tournament.Stages;

        // for (int j = 0; j < nextTeams.Count; j++)
        // {
        //     var team = _teamService.GetByTag(nextTeams.ElementAt(j));
        //     nextTeamsTemp.Add(team);
        // }

        for (int i = 0; i < tournament.Stages.Count; i++)
        {
            if (!(nextTeamsTemp.Contains(tournament.Stages.ElementAt(i))))
            {
                TeamTournament teamTournamentTemp = new TeamTournament();

                var team = _teamService.GetByTag(tournament.Stages.ElementAt(i).Tag);
                team.Defeats++;

                teamTournamentTemp.TeamId = tournament.Stages.ElementAt(i).TeamId;
                teamTournamentTemp.TournamentId = tournament.TournamentId;
                teamTournamentTemp.Position = Int32.Parse(tournament.Stage);
                tournament.Stages.Remove(tournament.Stages.ElementAt(i));

                _context.TeamTournaments.Add(teamTournamentTemp);
                _context.Teams.Update(team);
                _context.SaveChanges();
            }
        }

        tournament.Stages = nextTeamsTemp;
        setTeamWins(nextTeamsTemp);
        var index = FindStage(v4Temp, tournament.Stage);

        if (tournament.Stages.Count == 1)
        {
            tournament.FinalWinner = tournament.Stages.First().Tag;
            var winner = _teamService.GetByTag(tournament.Stages.First().Tag);
            winner.TournamentsWon++;
            tournament.State = Status.Closed;

            _context.Teams.Update(winner);
            _context.SaveChanges();
        }
        else
        {
            if (index == -1)
            {
                throw new Exception("Erro que não devia dar");
            }
            else
            {
                if (tournament.MaxTeams == 4)
                {
                    tournament.Stage = v4Temp[index + 1];
                }

                if (tournament.MaxTeams == 8)
                {
                    tournament.Stage = v8Temp[index + 1];
                }

                if (tournament.MaxTeams == 16)
                {
                    tournament.Stage = v16Temp[index + 1];
                }
            }
        }

        // _context.Tournaments.Update(tournament);
        // _context.SaveChanges();

        //return tournament;
    }

    public List<TeamTournament> GetTeamsAndStageByTournament(int id)
    {
        return _context.TeamTournaments.Where(x => x.TournamentId == id).ToList();
    }

    /// <summary>
    /// Método que atribui as estatisticas de vitorias às equipas que passam
    /// </summary>
    private void setTeamWins(List<Team> teams)
    {
        for (int i = 0; i < teams.Count; i++)
        {
            teams.ElementAt(i).Wins++;

            _context.Teams.Update(teams.ElementAt(i));
            _context.SaveChanges();
        }
    }


    /// <summary>
    /// Método que retorna todos o indice do stage atual
    /// </summary>
    /// <returns>Índice do stage atual</returns>
    private int FindStage(string[] vX, string stageAtual)
    {
        for (int i = 0; i < vX.Length; i++)
        {
            if (vX[i] == stageAtual) return i;
        }

        return -1;
    }

    /// <summary>
    /// Método que retorna todos os torneios existentes
    /// </summary>
    /// <returns>Todos os torneios existentes</returns>
    public IEnumerable<Tournament> GetAll()
    {
        return _context.Tournaments.ToList();
    }

    /// <summary>
    /// Método que retorna todos os torneios criados pelo user logado
    /// </summary>
    /// <param name="userID">Nickname do user logado</param>
    /// <returns>Todos os torneios criados pelo user</returns>
    public IEnumerable<Tournament> GetAllUserTournaments(string userID)
    {
        var myTournaments = new List<Tournament>();
        var allTour = _context.Tournaments.ToList();
        foreach (var t in allTour)
        {
            if (t.CreatorNickname == userID)
            {
                myTournaments.Add(t);
            }
        }

        return myTournaments;
    }

    /// <summary>
    /// Método que retorna um torneio através de um ID
    /// </summary>
    /// <param name="id">ID do torneio a retornar</param>
    /// <returns>Torneio com ID fornecido</returns>
    public Tournament GetById(int id)
    {
        return _context.Tournaments.Find(id);
    }

    /// <summary>
    /// Método que permite a criação de um torneio
    /// </summary>
    /// <param name="request">Dados escolhidos pelo criador do torneio</param>
    /// <param name="userID">Nickname do utilizador logado, que fica criador do torneio</param>
    /// <returns>Torneio criado</returns>
    /// <exception cref="AppException">Exceção caso o torneio a criar falhe nas validações</exception>
    public Tournament CreateTournament(CreateTournamentRequest request, string userID)
    {
        var tournament = new Tournament
        {
            Name = request.Name?.Trim(),
            Description = request.Description,
            Format = request.Format,
            MaxTeams = request.MaxTeams,
            Rank = request.Rank,
            Region = request.Region,
            Date = request.Date,
            Prize = request.Prize,
            Poster = request.Poster,
        };

        if (string.IsNullOrEmpty(tournament.Name))
            throw new AppException("Tournament name is required.");
        if (tournament.MaxTeams != 4 && tournament.MaxTeams != 8 && tournament.MaxTeams != 16)
            throw new AppException("The numbers of teams of the tournament should be 4,8 or 16.");
        if (tournament.Rank == null)
            throw new AppException("Choose a rank.");
        if (tournament.Date < System.DateTime.Now)
            throw new AppException("Invalid date.");
        if (tournament.Region == null)
            throw new AppException("Choose a region.");
        if (tournament.Poster != null)
            tournament.Poster = _images.RequireExisting(tournament.Poster);

        tournament.NumberOfTeams = 0;
        tournament.CreatorNickname = userID;
        tournament.State = Status.NotPublished;
        tournament.Stages = new List<Team>();


        _context.Tournaments.Add(tournament);
        _context.SaveChanges();
        return tournament;
    }

    /// <summary>
    /// Método que permite a edição de um torneio
    /// </summary>
    /// <param name="id">Torneio a ser editado</param>
    /// <param name="tournament">Torneio com edições feitas</param>
    /// <param name="userID">ID do utilizador logado</param>
    /// <returns>Torneio editado</returns>
    /// <exception cref="AppException">Exceção caso a equipa a criar falhe nas validações</exception>
    public Tournament UpdateTournament(int id, UpdateTournamentRequest tournament, string userID)
    {
        var tournamentSer = _context.Tournaments.Find(id);

        if (tournamentSer == null)
            throw new AppException("Tournament not found!");

        var oldPoster = tournamentSer.Poster;

        if (tournamentSer.CreatorNickname == userID)
        {
            if (tournamentSer.State == Status.NotPublished)
            {
                if (tournament.Name != null)
                {
                    tournamentSer.Name = tournament.Name;
                }

                if (tournament.Description != null)
                {
                    tournamentSer.Description = tournament.Description;
                }

                if (tournament.Format != null)
                {
                    tournamentSer.Format = tournament.Format.Value;
                }

                if (tournament.MaxTeams != 0)
                {
                    if (tournament.MaxTeams != 4 && tournament.MaxTeams != 8 && tournament.MaxTeams != 16)
                    {
                        throw new AppException("The numbers of teams of the tournament should be 4, 8 or 16.");
                    }
                    else
                    {
                        tournamentSer.MaxTeams = tournament.MaxTeams;
                    }
                }

                if (tournament.Rank != null)
                {
                    tournamentSer.Rank = tournament.Rank;
                }

                if (tournament.Date > System.DateTime.Now)
                {
                    tournamentSer.Date = tournament.Date;
                }
                else
                {
                    if (tournamentSer.Date < System.DateTime.Now)
                    {
                        throw new AppException("Invalid date.");
                    }
                }

                if (tournament.Poster != tournamentSer.Poster && tournament.Poster != null)
                {
                    tournamentSer.Poster = _images.RequireExisting(tournament.Poster);
                }

                if (tournament.Region != null)
                {
                    tournamentSer.Region = tournament.Region;
                }
            }
            else
            {
                throw new AppException("Tournament already published");
            }
        }
        else
        {
            throw new AppException("User logged in is not the tournament creator.");
        }

        _context.Tournaments.Update(tournamentSer);
        _context.SaveChanges();

        if (tournamentSer.Poster != oldPoster)
            _images.DeleteIfUnused(oldPoster);

        return GetById(tournamentSer.TournamentId);
    }

    /// <summary>
    /// Método que permite a eliminação de um torneio.
    /// </summary>
    /// <param name="id">ID do torneio a eliminar</param>
    /// <param name="userID">ID do utilizador logado</param>
    public void DeleteTournament(int id, string userID)
    {
        var tournament = _context.Tournaments.Find(id);
        if (tournament != null && tournament.CreatorNickname == userID)
        {
            // The database deletes the matches along with it, but not the placements.
            _context.TeamTournaments.RemoveRange(tournament.TeamTournaments);
            _context.Tournaments.Remove(tournament);
            _context.SaveChanges();

            _images.DeleteIfUnused(tournament.Poster);
        }
        else
        {
            throw new AppException("User logged in is not the tournament creator.");
        }
    }

    /// <summary>
    /// Método que permite a publicação de um torneio.
    /// </summary>
    /// <param name="id">ID do torneio a ser publicado</param>
    /// <param name="userID">ID do utilizador logado</param>
    public void PublishTournament(int id, string userID)
    {
        var tournament = _context.Tournaments.Find(id)
            ?? throw new AppException("Tournament not found.");
        if (tournament.CreatorNickname != userID)
        {
            throw new AppException("User logged in is not the tournament creator.");
        }
        if (tournament.State != Status.NotPublished)
        {
            throw new AppException("Only an unpublished tournament can be published.");
        }

        tournament.State = Status.Published;
    }

    /// <summary>
    /// Método que permite adicionar uma equipa a um torneio.
    /// </summary>
    /// <param name="id">ID do torneio no qual irá entrar a equipa.</param>
    public void AddTeam(int id, string userNickname)
    {
        var tournament = GetById(id)
            ?? throw new AppException("Tournament not found.");
        var user = _context.Users.SingleOrDefault(x => x.Nickname == userNickname)
            ?? throw new AppException("User not found.");

        if (tournament.State != Status.Published)
        {
            throw new AppException("Teams can only join a published tournament that hasn't started.");
        }

        if (tournament.NumberOfTeams >= tournament.MaxTeams)
        {
            throw new AppException("Full tournament, try another.");
        }

        if (user.TeamTag == null)
        {
            throw new AppException("User does not belong to any team.");
        }
        else
        {
            var team = _context.Teams.SingleOrDefault(x => x.Tag == user.TeamTag);

            if (team == null || team.TeamLeader != user.Nickname)
            {
                throw new AppException("Only teamLeader will be able to register for the tournament.");
            }

            // Rank and region must be real: every player's Riot account has to be verified.
            var unverified = team.Members.Where(m => m.LinkedAccount?.Validated != true).Select(m => m.Nickname).ToList();
            if (unverified.Count > 0)
            {
                throw new AppException($"Every member must verify their Riot account first: {string.Join(", ", unverified)}.");
            }
            else if (tournament.Stages.Any(t => t.TeamId == team.TeamId))
            {
                throw new AppException("Your team has already joined this tournament.");
            }
            else if (team.Rank != tournament.Rank)
            {
                throw new AppException("The team's rank is not in agreement.");
            }
            else if (user.LinkedAccount?.Region != tournament.Region)
            {
                throw new AppException("The team region does not belong to the tournament region.");
            }
            else
            {
                tournament.Stages.Add(team);
                team.Tournament.Add(tournament);
                tournament.NumberOfTeams++;

                _context.Teams.Update(team);
                _context.Tournaments.Update(tournament);
            }
        }

        _context.SaveChanges();
    }
}
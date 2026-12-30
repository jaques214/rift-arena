using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using RiftArena.Models.Contexts;
using RiftArena.Models;
using RiftArena.Models.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using System.IO;
using System.Net.Http.Headers;
using System.Collections.Generic;
using System.Linq;

namespace RiftArena.Controllers;

[Route("api/[controller]")]
[ApiController]
public class TournamentsController : ControllerBase
{
    private readonly RiftArenaContext _context;
    private readonly ITournamentService _service;
    private readonly IRoundRobinService _roundRobin;

    public TournamentsController(RiftArenaContext context, ITournamentService service, IRoundRobinService roundRobin) {
        _context = context;
        _service = service;
        _roundRobin = roundRobin;
    }

    //POST: api/Tournaments/createTournament
    /// <summary>
    /// Método que permite ao utilizador logado criar um torneio.
    /// </summary>
    /// <param name="request">Dados do torneio a ser criado.</param>
    /// <returns>Dados do torneio criado.</returns>
    [HttpPost("createTournament"), Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]
    [ProducesResponseType<TournamentResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ErrorResponse>(StatusCodes.Status400BadRequest)]
    public IActionResult createTournament([FromBody] CreateTournamentRequest request) {
        var tournament = _service.CreateTournament(request, User.Identity.Name);
        return CreatedAtRoute("GetTournament", new { id = tournament.TournamentId }, TournamentResponse.From(tournament));
    }

    //POST: api/Tournaments/StartTournament
    /// <summary>
    /// Método que permite ao utilizador logado iniciar um torneio.
    /// </summary>
    /// <param name="tournament">Dados do torneio a ser iniciado.</param>
    /// <returns>Dados do torneio iniciado.</returns>
    [HttpPost("startTournament/{id:int}"), Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType<ErrorResponse>(StatusCodes.Status400BadRequest)]
    public IActionResult startTournament(int id)
    {
        _service.StartTournament(id, User.Identity.Name);
        _context.SaveChanges();
        return Ok();
    }
        
    /*[HttpPost("{id:int}/nextStage"), Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]
    public IActionResult nextStage([FromBody] List<string> nextTeams,int id)
    {
        _service.nextStage(nextTeams,id);
        _context.SaveChanges();
        return Ok();
    }*/

       
    /// <summary>
    /// Método que permite ver as teams todas de um torneio e o seu stage.
    /// </summary>
    /// <param name="id">Id do torneio.</param>
    /// <returns>Equipas e posição no torneio.</returns>
    [HttpGet("{id:int}/getTeamsInTournament", Name = "GetTeamsAndStagesInTournament")]
    [ProducesResponseType<List<TeamPlacementResponse>>(StatusCodes.Status200OK)]
    public IActionResult GetTeamsAndStagesInTournament(int id)
    {
        return Ok(_service.GetTeamsAndStageByTournament(id).Select(TeamPlacementResponse.From).ToList());
    }



    //GET: api/Tournaments/{id:int}
    /// <summary>
    /// Método que retorna os dados do torneio a ser pesquisado pelo seu id.
    /// </summary>
    /// <param name="id">ID do torneio a ser pesquisado.</param>
    /// <returns>OK 200 e dados do torneio a ser pesquisado ou Bad Request 400 caso não exita o torneio a ser pesquisado.</returns>
    [HttpGet("{id:int}", Name = "GetTournament")]
    [ProducesResponseType<TournamentResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public ActionResult<TournamentResponse> GetByID(int id) {
        var tournament = _service.GetById(id);
        if (tournament == null) {
            return NotFound();
        }
        return TournamentResponse.From(tournament);
    }

    //GET: api/Tournaments
    /// <summary>
    /// Método que retorna uma lista com todos os torneios criados.
    /// </summary>
    /// <returns>OK 200 e lista dos torneios ou No content 204 caso não haja conteúdo.</returns>
    [HttpGet]
    [ProducesResponseType<IEnumerable<TournamentResponse>>(StatusCodes.Status200OK)]
    public ActionResult<IEnumerable<TournamentResponse>> GetAll() {
        return Ok(_service.GetAll().Select(TournamentResponse.From).ToList());
    }
    /// <summary>
    /// Método que retorna uma lista com todos os torneios criados pelo user logado.
    /// </summary>
    /// <returns>Ok 200 e lista dos torneios criados pelo user logado ou No content 204 caso não haja conteúdo.</returns>
    [HttpGet("getUserTournaments"), Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]
    [ProducesResponseType<IEnumerable<TournamentResponse>>(StatusCodes.Status200OK)]
    public ActionResult<IEnumerable<TournamentResponse>> GetAllUserTournaments()
    {
        return Ok(_service.GetAllUserTournaments(User.Identity.Name).Select(TournamentResponse.From).ToList());
    }
    //DELETE: api/Tournaments/{id}
    /// <summary>
    /// Método que permite eliminar um torneio criado e não publicado.
    /// </summary>
    /// <param name="id">ID do torneio a ser eliminado.</param>
    /// <returns>OK 200</returns>
    [HttpDelete("{id:int}"), Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType<ErrorResponse>(StatusCodes.Status400BadRequest)]
    public ActionResult DeleteTournament(int id) {
        _service.DeleteTournament(id, User.Identity.Name);
        _context.SaveChanges();
        return Ok();
    }

    //PUT: api/Tournaments/{id}
    /// <summary>
    /// Método que permite alterar os dados de um torneio.
    /// </summary>
    /// <param name="id">ID do torneio cujos dados serão alterados.</param>
    /// <param name="tournament">Dados do torneio para serem atualizados.</param>
    /// <returns>OK 200</returns>
    [HttpPut("{id:int}"), Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ErrorResponse>(StatusCodes.Status400BadRequest)]
    public IActionResult UpdateTournament(int id, [FromBody] UpdateTournamentRequest tournament) {
        _service.UpdateTournament(id, tournament, User.Identity.Name);
        _context.SaveChanges();
        return Ok();
    }

    //PUT: api/Tournaments/{id:int}/publish
    /// <summary>
    /// Método que permite publicar um torneio criado.
    /// </summary>
    /// <param name="id">ID do torneio a ser publicado.</param>
    /// <returns>OK 200</returns>
    [HttpPut("{id:int}/publish"), Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType<ErrorResponse>(StatusCodes.Status400BadRequest)]
    public ActionResult PublishTournament(int id)
    {
        _service.PublishTournament(id, User.Identity.Name);
        _context.SaveChanges();
        return Ok();
    }

    /// <summary>
    /// Método que permite adicionar a equipa de um utilizador logado ao torneio.
    /// </summary>
    /// <param name="id">ID do torneio a ser atualizado.</param>
    /// <returns>Ok 200</returns>
    [HttpPut("{id:int}/addMyTeam"), Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType<ErrorResponse>(StatusCodes.Status400BadRequest)]
    public ActionResult AddTeam(int id){
        _service.AddTeam(id, User.Identity.Name);
        return Ok();
    }

    /// <summary>The matches of a round robin tournament, by round. Empty until it starts.</summary>
    [HttpGet("{id:int}/matches")]
    [ProducesResponseType<List<MatchResponse>>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public ActionResult<List<MatchResponse>> GetMatches(int id)
    {
        if (_service.GetById(id) == null)
            return NotFound();
        return _roundRobin.GetMatches(id).Select(MatchResponse.From).ToList();
    }

    /// <summary>The table of a round robin tournament, best team first. Empty until it starts.</summary>
    [HttpGet("{id:int}/standings")]
    [ProducesResponseType<List<Standing>>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public ActionResult<List<Standing>> GetStandings(int id)
    {
        if (_service.GetById(id) == null)
            return NotFound();
        return _roundRobin.GetStandings(id);
    }

    /// <summary>
    /// Records or corrects who won a match. Only the tournament's creator can, until it closes.
    /// Changing a result removes the playoff rounds drawn after it.
    /// </summary>
    [HttpPut("{id:int}/matches/{matchId:int}/result"), Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType<ErrorResponse>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ErrorResponse>(StatusCodes.Status409Conflict)]
    public ActionResult SetMatchResult(int id, int matchId, [FromBody] MatchResultRequest request)
    {
        _roundRobin.SetResult(id, matchId, request.Winner.Value, User.Identity.Name);
        return Ok();
    }

    /// <summary>
    /// Closes a round robin tournament once every match has a result. If teams are tied for first, it
    /// stays ONLINE and gets a playoff round between them instead.
    /// </summary>
    /// <returns>The tournament, CLOSED or still ONLINE.</returns>
    [HttpPost("{id:int}/finish"), Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]
    [ProducesResponseType<TournamentResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ErrorResponse>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ErrorResponse>(StatusCodes.Status409Conflict)]
    public ActionResult<TournamentResponse> Finish(int id)
    {
        return TournamentResponse.From(_roundRobin.Finish(id, User.Identity.Name));
    }
}
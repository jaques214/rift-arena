using System;
using System.Collections.Generic;
using System.Text;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using RiftArena.Models.Contexts;
using RiftArena.Models;
using RiftArena.Models.Services;
using Microsoft.Extensions.Options;

using Microsoft.Data.SqlClient;
using Microsoft.IdentityModel.Tokens;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.RateLimiting;
using System.Security.Claims;
using System.IdentityModel.Tokens.Jwt;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using RiftArena.Helpers;
using Newtonsoft.Json;
using System.Web;
using System.IO;
using System.Net.Http.Headers;

namespace RiftArena.Controllers;

//Classe referente ao controller dos utilizadores
[Route("api/[controller]")]
[ApiController]
public class UsersController : ControllerBase
{
    //Context da BD
    private readonly RiftArenaContext _context;
    private readonly IUserService _userService;
    private readonly ITeamService _teamService;
    private readonly AppSettings _appSettings;

    public UsersController(RiftArenaContext context, IUserService userService, IOptions<AppSettings> appSettings, ITeamService teamService)
    {
        _context = context;
        _userService = userService;
        _appSettings = appSettings.Value;
        _teamService = teamService;

    }

    //GET: api/Users/requests
    /// <summary>
    /// Método que returnará uma lista de todos os pedidos do utilizador logado.
    /// </summary>
    /// <returns>OK 200 e uma lista com os pedidos do utilizador logado</returns>
    [HttpGet("requests", Name = "GetUserRequests"), Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]
    [ProducesResponseType<List<InviteResponse>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ErrorResponse>(StatusCodes.Status400BadRequest)]
    public ActionResult GetAllRequestsByUserId()
    {
        var list = _userService.GetAllRequestsOfUserById(User.Identity.Name);

        return Ok(list.Select(InviteResponse.From).ToList());
    }

    //POST: api/Users/vincularConta
    /// <summary>
    /// Método que vinculará uma conta RIOT ao utilizador logado
    /// </summary>
    /// <param name="acc">Riot ID (game name e tag) e região da conta RIOT a ser vinculada</param>
    /// <returns>OK 200 ou Bad Request 400 e mensagem de erro</returns>
    [HttpPost("vincularConta"), Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]
    [EnableRateLimiting(RateLimits.Riot)]
    [ProducesResponseType<CurrentUserResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ErrorResponse>(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult> linkContaRiot([FromBody] LinkRiotRequest acc)
    {
        User userTemp = await _userService.LinkRiotAsync(User.Identity.Name, acc.GameName, acc.TagLine, acc.Region);
        _context.SaveChanges();
        return Ok(CurrentUserResponse.From(userTemp));
    }

    //POST: api/Users/validarConta
    /// <summary>
    /// Método que valida a conta linkada pelo utiliazador logado, pelo ícone que tem equipado
    /// </summary>
    /// <returns>OK 200 ou Bad Request 400 e mensagem de erro</returns>
    [HttpPost("validarConta"), Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]
    [EnableRateLimiting(RateLimits.Riot)]
    [ProducesResponseType<RiotValidationResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ErrorResponse>(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult> ValidateRiotAccount()
    {
        try
        {
            var linked = await _userService.ValidateRiotAsync(User.Identity.Name);
            return Ok(new
            {
                Nickname = User.Identity.Name,
                linked.Rank,
                linked.ProfileIconID,
                linked.Validated
            });
        }
        finally
        {
            // Keep the refreshed rank/level/icon even when the icon check fails
            // (the AppException then reaches AppExceptionFilter as a 400).
            _context.SaveChanges();
        }
    }

    //Vai atualizar as informações da conta Riot do utilizador
    [HttpPost("updateRiot"), Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]
    [EnableRateLimiting(RateLimits.Riot)]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType<ErrorResponse>(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult> UpdateStatsRiotAccount()
    {
        await _userService.UpdateRiotAccountAsync(User.Identity.Name);
        _context.SaveChanges();
        return Ok();
    }


    //POST: api/Users/desvincular
    /// <summary>
    /// Método que desvinculará a conta RIOT do utilizador logado.
    /// </summary>
    /// <returns>OK 200</returns>
    [HttpPost("desvincularConta"), Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType<ErrorResponse>(StatusCodes.Status400BadRequest)]
    public IActionResult DesvincularContaRiot()
    {
        _userService.UnlinkRiot(User.Identity.Name);
        return Ok();
    }

    //POST: api/Users/register
    /// <summary>
    /// Método para registar um utilizador.
    /// </summary>
    /// <param name="user">Utilizador a ser registado.</param>
    /// <returns>Ok 200 e utilizador registado ou Bad Request 400 e mensagem de erro</returns>
    [AllowAnonymous]
    [HttpPost("register")]
    [EnableRateLimiting(RateLimits.Register)]
    [ProducesResponseType<TokenResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ErrorResponse>(StatusCodes.Status400BadRequest)]
    public IActionResult Register([FromBody] RegisterRequest request)
    {
        var user = new User
        {
            Nickname = request.Nickname,
            Email = request.Email
        };
        _userService.Create(user, request.Password);
        _context.SaveChanges();

        return LoginAuthenticate(new LoginRequest
        {
            Nickname = request.Nickname,
            Password = request.Password
        });
        //return CreatedAtRoute("GetUser", new { username = user.Nickname }, user);
    }


    //POST: api/Users/createRequest
    [HttpPost("createRequest"), Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType<ErrorResponse>(StatusCodes.Status400BadRequest)]
    public IActionResult CreateRequestByUser([FromBody] User userSent)
    {
        User user = _userService.GetByUsername(User.Identity.Name);

        var team = user?.TeamTag == null ? null : _teamService.GetByTag(user.TeamTag);
        if (team == null || team.TeamLeader != user.Nickname)
        {
            return BadRequest(new ErrorResponse("Only a team leader can invite players."));
        }

        _userService.CreateRequest(userSent?.Nickname, team);
        _context.SaveChanges();
        return Ok();
    }



    //GET: api/Users/{username: string}
    /// <summary>
    /// Método que retorna os dados do utilizador pesquisado pelo seu nickname.
    /// </summary>
    /// <param name="username">Nickname do utilizador a ser pesquisado.</param>
    /// <returns>Os dados do utilizador pesquisado.</returns>
    [HttpGet("{username}", Name = "GetUser")]
    [ProducesResponseType<UserResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public ActionResult<UserResponse> GetByUsername(string username)
    {
        var user = _userService.GetByUsername(username);
        if (user == null)
        {
            return NotFound();
        }
        return UserResponse.From(user);
    }

    /// <summary>
    /// Método que retorna os dados do utilizador logado.
    /// </summary>
    /// <returns>Os dados do utilizador logado.</returns>
    [HttpGet("withToken"), Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]
    [ProducesResponseType<CurrentUserResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public ActionResult<CurrentUserResponse> GetByToken()
    {
        var user = _userService.GetByUsername(User.Identity.Name);
        if (user == null)
        {
            return NotFound();
        }
        return CurrentUserResponse.From(user);
    }

    //GET: api/Users 
    /// <summary>
    /// Método que retorna uma lista com todos os utilizadores registados.
    /// </summary>
    /// <returns>OK 200 e lista com todos os utilizadores registados.</returns>
    [HttpGet]
    [ProducesResponseType<IEnumerable<UserResponse>>(StatusCodes.Status200OK)]
    public ActionResult GetAll()
    {
        return Ok(_userService.GetAll().Select(UserResponse.From).ToList());
    }

    //DELETE: api/Users
    /// <summary>
    /// Método que elimina a conta do utilizador logado.
    /// </summary>
    /// <returns>OK 200 ou Not Found 404 se o utilizador logado já não existir</returns>
    [HttpDelete, Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public ActionResult Delete()
    {
        var user = _userService.GetByUsername(User.Identity.Name);
        if (user == null)
        {
            return NotFound();
        }
        else
        {
            _userService.Delete(User.Identity.Name);
            return Ok();
        }

    }

    //PUT: api/Users
    /// <summary>
    /// Método que permite a
    /// </summary>
    [HttpPut, Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ErrorResponse>(StatusCodes.Status400BadRequest)]
    public IActionResult Update([FromBody] User user)
    {
        _userService.Update(user, User.Identity.Name);
        _context.SaveChanges();

        return Ok();

    }

    //POST: api/Users/login
    /// <summary>
    /// Método que permite logar um utilizador.
    /// </summary>
    /// <param name="userLogin">Username e password do utilizador.</param>
    /// <returns>OK 200 e ID, nickname e token do utilizador.</returns>
    [AllowAnonymous]
    [HttpPost("login")]
    [EnableRateLimiting(RateLimits.Login)]
    [ProducesResponseType<TokenResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ErrorResponse>(StatusCodes.Status400BadRequest)]
    public IActionResult LoginAuthenticate([FromBody] LoginRequest userLogin)
    {

        var user = _userService.Authenticate(userLogin.Nickname, userLogin.Password);
        if (user == null)
        {
            return BadRequest(new { message = "Username or password is incorrect." });
        }

        var key = Encoding.ASCII.GetBytes(_appSettings.Token);
        var tokenString = _userService.GenerateToken(key, user);

        return Ok(new
        {
            Token = tokenString
        });
    }

    //POST: api/Users/acceptRequest
    /// <summary>
    /// Método que irá aceitar um pedido que o utilizador logado tem de modo a entrar numa equipa.
    /// </summary>
    /// <param name="request">(verificar)</param>
    /// <returns>OK 200 ou Bad Request 400 caso (especificar)</returns>
    [HttpPost("acceptRequest"), Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ErrorResponse>(StatusCodes.Status400BadRequest)]
    public IActionResult AcceptRequests([FromBody] Request request)
    {
        var user = _userService.GetByUsername(User.Identity.Name);
        var req = _context.Requests.Find(request.RequestId);

        // Only the invited player can accept, and only an invite from a team that still exists.
        if (req == null || req.Team == null || !user.Requests.Contains(req))
        {
            return BadRequest(new ErrorResponse("Invite not found."));
        }

        // Checks the player isn't in a team already, the team isn't full and the regions match.
        _teamService.AddMember(user.Nickname, req.Team.TeamId);

        req.Accepted = true;
        user.Requests.Remove(req);
        _context.SaveChanges();

        return Ok();
    }

    //POST: api/Users/refuseRequest
    /// <summary>
    /// Método que permite ao utilizador logado recusar um dos seus pedidos.
    /// </summary>
    /// <param name="request">(verificar)</param>
    /// <returns>OK 200</returns>
    [HttpPost("refuseRequest"), Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public IActionResult RefuseRequest([FromBody] Request request)
    {
        var user = _userService.GetByUsername(User.Identity.Name);
        var req = _context.Requests.Find(request.RequestId);


        if (user.Requests.Contains(req))
        {
            req.Accepted = false;
            user.Requests.Remove(req);
            _context.Update(req);
            _context.Update(user);
            _context.SaveChanges();
            return Ok();
        }
        else
        {
            return BadRequest();
        }
    }
        
        
}
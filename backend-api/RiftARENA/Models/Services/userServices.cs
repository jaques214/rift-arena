using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using RiftArena.Models;
using RiftArena.Helpers;
using RiftArena.Models.Contexts;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

using Microsoft.IdentityModel.Tokens;
using System.Security.Claims;
using System.Security.Cryptography;
using Microsoft.AspNetCore.Identity;
using System.IdentityModel.Tokens.Jwt;
using System.IO;

namespace RiftArena.Models.Services;

//Interface de UserService com os métodos e funções a implementar
public interface IUserService
{
    User Authenticate(string username, string password);
    String GenerateToken(byte[] key, User user);
    IEnumerable<User> GetAll();
    User GetByUsername(string nickname);
    User Create(User user, string password);
    void Update(User user,string userNickname, string password = null);
    void Delete(string username);
    Task<User> LinkRiotAsync(string userNickname, string gameName, string tagLine, string region);
    Task<LinkedAccount> ValidateRiotAsync(string userNickname);
    User UnlinkRiot(string userID);
    List<Request> GetAllRequestsOfUserById(string userID);
    Task UpdateRiotAccountAsync(string userNickname);

    Request CreateRequest(string nickname,Team team);

}
public class UserServices : IUserService
{
    private RiftArenaContext _context;
    private readonly IRiotAccountService _riot;
    private readonly IImageStore _images;
    private readonly ITeamService _teams;


    public UserServices(RiftArenaContext context, IRiotAccountService riot, IImageStore images, ITeamService teams)
    {
        _context = context;
        _riot = riot;
        _images = images;
        _teams = teams;
    }

    //Retorna uma lista com os pedidos de um determinado User
    public List<Request> GetAllRequestsOfUserById(string userID)
    {
        User userTemp = GetByUsername(userID);

        if (userTemp == null)
        {
            throw new AppException("Account not found");
        }

        return userTemp.Requests;
    }
    // A player proves they own a Riot account by equipping a profile icon picked at random when they
    // link it. Icons 0–28 are the starter icons every account owns.
    private const int FirstStarterIconId = 0;
    private const int LastStarterIconId = 28;

    private static int NewVerificationIconId(int currentIconId)
    {
        // Never the icon already equipped, or the check would pass without the player doing anything.
        int icon;
        do
        {
            icon = RandomNumberGenerator.GetInt32(FirstStarterIconId, LastStarterIconId + 1);
        } while (icon == currentIconId);
        return icon;
    }

    //Conecta a conta riot retornando já o user atualizado
    public async Task<User> LinkRiotAsync(string userNickname, string gameName, string tagLine, string region)
    {
        User userTemp = GetByUsername(userNickname) ?? throw new AppException("User not found");

        if (userTemp.LinkedAccount != null)
            throw new AppException("You already have a Riot account linked. Unlink it first.");

        var player = await _riot.GetPlayerByRiotIdAsync(gameName, tagLine, region);

        // Only a verified link keeps others out. An unverified one proves nothing, so whoever links the
        // account next takes it over, and the first to verify keeps it.
        var holder = _context.Users.FirstOrDefault(u => u.LinkedAccount.Puuid == player.Puuid);
        if (holder != null)
        {
            if (holder.LinkedAccount.Validated)
                throw new AppException($"{player.RiotId} is already linked to another RiftArena account.");

            holder.LinkedAccount = null;
            holder.ContaRiot = null;
        }

        // A row left behind by an earlier unlink is reused instead of clashing on the PUUID key.
        var linkedTemp = _context.LinkedAccounts.Find(player.Puuid);
        if (linkedTemp == null)
        {
            linkedTemp = new LinkedAccount { Puuid = player.Puuid };
            _context.LinkedAccounts.Add(linkedTemp);
        }

        Apply(linkedTemp, player);
        // Whatever an earlier holder of the row proved doesn't carry over.
        linkedTemp.Validated = false;
        linkedTemp.VerificationIconId = NewVerificationIconId(player.ProfileIconId);
        userTemp.LinkedAccount = linkedTemp;
        userTemp.ContaRiot = player.RiotId;

        return userTemp;
    }

    //Atualiza o Riot ID, rank, nível e ícone da conta Riot vinculada
    public async Task UpdateRiotAccountAsync(string userNickname)
    {
        var linkedTemp = GetLinkedAccount(userNickname);

        var player = await _riot.GetPlayerByPuuidAsync(linkedTemp.Puuid, linkedTemp.Region);
        Apply(linkedTemp, player);
        GetByUsername(userNickname).ContaRiot = player.RiotId;
    }

    //Valida a conta com o ícone que o jogador tem equipado agora
    public async Task<LinkedAccount> ValidateRiotAsync(string userNickname)
    {
        var linkedTemp = GetLinkedAccount(userNickname);

        var player = await _riot.GetPlayerByPuuidAsync(linkedTemp.Puuid, linkedTemp.Region);
        Apply(linkedTemp, player);

        if (linkedTemp.Validated)
            return linkedTemp;

        // Links made before icons were picked at random have none yet.
        if (linkedTemp.VerificationIconId == null)
        {
            linkedTemp.VerificationIconId = NewVerificationIconId(player.ProfileIconId);
            throw new AppException($"Equip profile icon {linkedTemp.VerificationIconId} in the League client, then try again.");
        }

        if (player.ProfileIconId != linkedTemp.VerificationIconId)
            throw new AppException($"Equip profile icon {linkedTemp.VerificationIconId} in the League client, then try again.");

        // Once verified, the player may change their icon back.
        linkedTemp.Validated = true;
        linkedTemp.VerificationIconId = null;
        return linkedTemp;
    }

    private LinkedAccount GetLinkedAccount(string userNickname)
    {
        User userTemp = GetByUsername(userNickname) ?? throw new AppException("User not found");
        return userTemp.LinkedAccount ?? throw new AppException("No riot account linked to you.");
    }

    private static void Apply(LinkedAccount linked, RiotPlayer player)
    {
        linked.GameName = player.GameName;
        linked.TagLine = player.TagLine;
        linked.Username = player.RiotId;
        linked.Region = player.Region;
        linked.ProfileIconID = player.ProfileIconId;
        linked.SummonerLevel = player.SummonerLevel;
        linked.Rank = player.Rank;
    }

    //Desvincula a conta RIOT vinculada de um user
    public User UnlinkRiot(string userID)
    {
        User userTemp = GetByUsername(userID);

        if (userTemp?.LinkedAccount == null)
        {
            throw new AppException("Riot account not found");
        }
        if(userTemp.TeamTag != null)
        {
            throw new AppException("Can't unlink your account. Exit your team first before unlinking your RIOT account.");
        }

        _context.LinkedAccounts.Remove(userTemp.LinkedAccount);
        userTemp.LinkedAccount = null;
        userTemp.ContaRiot = null;
        _context.SaveChanges();

        return userTemp;
    }


    //Retorna todos os utilizadores registados 
    /// <summary>
    /// Método responsável por retornar todos os utilizadores guardados na base de dados.
    /// </summary>
    /// <returns>Uma lista de utilizadores guardados na base de dados.</returns>
    public IEnumerable<User> GetAll()
    {
        return _context.Users.ToList();
    }

    /// <summary>
    /// Método responsável por retornar um utilizador pesquisado pelo seu nickname.
    /// </summary>
    /// <param name="nickname">Nickname do utilizador a ser pesquisado.</param>
    /// <returns>Utilizador com o mesmo nickname.</returns>
    public User GetByUsername(string nickname)
    {
        return _context.Users.SingleOrDefault(x => x.Nickname == nickname);
    }

    /// <summary>
    /// Método responsável por modificar informações de um utilizador.
    /// </summary>
    /// <param name="userParam">Dados alterados do utilizador.</param>
    /// <param name="userNickname">Utilizador a alterar.</param>
    /// <param name="password">Password do utilizador.</param>
    /// 
    public void Update(User userParam,string userNickname ,string password = null)
    {
        var user = GetByUsername(userNickname);

        if (user == null)
            throw new AppException("User not found");

        // A missing Poster leaves the current one (editing the email doesn't send it).
        var oldPoster = user.Poster;
        if (userParam.Poster != null && userParam.Poster != user.Poster)
        {
            user.Poster = _images.RequireExisting(userParam.Poster);
        }
        if (userParam.Email != null)
        {
            user.Email = userParam.Email;
        }


        // update password if it was entered
        if (!string.IsNullOrWhiteSpace(password))
        {
            PasswordPolicy.Check(password);
            SetPassword(user, password);
        }

        _context.Users.Update(user);
        _context.SaveChanges();

        if (user.Poster != oldPoster)
            _images.DeleteIfUnused(oldPoster);
    }

    /// <summary>
    /// Método responsável por eliminar um utilizador.
    /// </summary>
    /// <param name="username">Nickname do utilizador a ser eliminado.</param>
    public void Delete(string username)
    {
        var user = GetByUsername(username);
        if (user != null)
        {
            // Teams and tournaments name their leader and creator by nickname. Deleting the account
            // from under them would leave them leaderless, so that's refused while they are active.
            if (_context.Teams.Any(t => t.TeamLeader == user.Nickname))
                throw new AppException("You lead a team. Make another member the leader, or delete the team, before deleting your account.");

            if (_context.Tournaments.Any(t => t.CreatorNickname == user.Nickname
                    && t.State != Status.Closed && t.State != Status.Canceled))
                throw new AppException("You have tournaments that haven't ended. Delete them, or wait for them to end, before deleting your account.");

            // A plain member leaves their team first, so its member count stays right.
            if (user.TeamTag != null && _teams.GetByTag(user.TeamTag) != null)
                _teams.LeaveTeam(user.Nickname, null);

            _context.Requests.RemoveRange(user.Requests.ToList());
            _context.Users.Remove(user);
            if (user.LinkedAccount != null)
                _context.LinkedAccounts.Remove(user.LinkedAccount);
            _context.SaveChanges();

            _images.DeleteIfUnused(user.Poster);
        }
    }

    /// <summary>
    /// Método responsável por criar um utilizador.
    /// </summary>
    /// <param name="user">Dados do utilizador a criar.</param>
    /// <param name="password">Password do utilizador a criar.</param>
    /// <returns>Utilizador criado</returns>
    public User Create(User user, string password)
    {
        // validation
        if (string.IsNullOrWhiteSpace(password))
            throw new AppException("Password is required");

        PasswordPolicy.Check(password);

        if (string.IsNullOrWhiteSpace(user.Nickname))
            throw new AppException("Nickname is required");

        // A deleted account's nickname stays taken while a team or (finished) tournament still names
        // it as leader or creator: its new owner would otherwise control them.
        if (_context.Users.Any(x => x.Nickname == user.Nickname)
            || _context.Teams.Any(t => t.TeamLeader == user.Nickname)
            || _context.Tournaments.Any(t => t.CreatorNickname == user.Nickname))
            throw new AppException("Username \"" + user.Nickname + "\" is already taken");

        SetPassword(user, password);

        _context.Users.Add(user);
        _context.SaveChanges();

        return user;
    }

    // Passwords are hashed with ASP.NET Core Identity's hasher: PBKDF2-HMAC-SHA512, 100,000 iterations,
    // random salt, all in one self-describing value that PasswordHash stores (PasswordSalt is then null).
    // Accounts created before used a single HMAC-SHA512 keyed by PasswordSalt. Those still verify and
    // are re-hashed the next time their owner logs in.
    private static readonly PasswordHasher<User> Hasher = new();

    // Verified against when the nickname doesn't exist, so a failed login takes as long either way
    // and its timing doesn't tell which nicknames are registered.
    private static readonly Lazy<string> MissingUserHash = new(() => Hasher.HashPassword(new User(), Guid.NewGuid().ToString()));

    private static void SetPassword(User user, string password)
    {
        user.PasswordHash = Convert.FromBase64String(Hasher.HashPassword(user, password));
        user.PasswordSalt = null;
    }

    private static bool VerifyPassword(User user, string password, out bool needsRehash)
    {
        needsRehash = false;
        if (user.PasswordHash is not { Length: > 0 })
            return false;

        if (user.PasswordSalt is { Length: > 0 })
        {
            using var hmac = new HMACSHA512(user.PasswordSalt);
            var computed = hmac.ComputeHash(System.Text.Encoding.UTF8.GetBytes(password));
            needsRehash = CryptographicOperations.FixedTimeEquals(computed, user.PasswordHash);
            return needsRehash;
        }

        var result = Hasher.VerifyHashedPassword(user, Convert.ToBase64String(user.PasswordHash), password);
        needsRehash = result == PasswordVerificationResult.SuccessRehashNeeded;
        return result != PasswordVerificationResult.Failed;
    }

    /// <summary>
    /// Método que permite autenticar um user.
    /// </summary>
    /// <param name="username">Nickname do utilizador</param>
    /// <param name="password">Password do utilizador.</param>
    /// <returns></returns>
    public User Authenticate(string username, string password)
    {
        if (String.IsNullOrWhiteSpace(username) || String.IsNullOrWhiteSpace(password))
        {
            return null;
        }

        var user = _context.Users.SingleOrDefault(x => x.Nickname == username);
        if (user == null)
        {
            Hasher.VerifyHashedPassword(new User(), MissingUserHash.Value, password);
            return null;
        }

        if (!VerifyPassword(user, password, out var needsRehash))
            return null;

        if (needsRehash)
        {
            SetPassword(user, password);
            _context.SaveChanges();
        }

        return user;
    }


    /// <summary>
    /// Método para gerar o token de um utilizador logado.
    /// </summary>
    /// <param name="key">Chave para criação do token.</param>
    /// <param name="user">Utilizador autenticado.</param>
    /// <returns>Token do utilizador autenticado.</returns>
    public string GenerateToken(byte[] key, User user)
    {
        // authentication successful so generate jwt token
        var tokenHandler = new JwtSecurityTokenHandler();
        var tokenDescription = new SecurityTokenDescriptor
        {
            Subject = new ClaimsIdentity(new Claim[]{
                new Claim(ClaimTypes.NameIdentifier, user.UserID.ToString()),
                new Claim(ClaimTypes.Name, user.Nickname)
            }),
            Expires = DateTime.UtcNow.AddDays(1),
            SigningCredentials = new Microsoft.IdentityModel.Tokens.SigningCredentials(new Microsoft.IdentityModel.Tokens.SymmetricSecurityKey(key), SecurityAlgorithms.HmacSha256Signature)
        };
        var token = tokenHandler.CreateToken(tokenDescription);

        return tokenHandler.WriteToken(token);
    }



    //Cria um request de um team leader para um determinado user entrar na sua equipa
    public Request CreateRequest(string nickname,Team team)
    {

        var userTemp = GetByUsername(nickname);

        if (userTemp != null)
        {
                
            Request request = new Request
            {
                UserNickname = userTemp.Nickname,
                Team = team,
                Accepted = false
            };

            if (userTemp.Requests.Any(r => r.Team?.TeamId == team.TeamId))
            {
                throw new AppException("Can't create another equal request.");
            }
               
            userTemp.Requests.Add(request);

            _context.Requests.Add(request);
            _context.SaveChanges();
            return request;

        }
        else
        {
            throw new AppException("User not found or non-existent.");
        }

    }
}
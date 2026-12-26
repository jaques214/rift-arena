using System;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using Camille.Enums;
using Camille.RiotGames;
using Camille.RiotGames.Util;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using RiftArena.Helpers;

namespace RiftArena.Models.Services;

/// <summary>A League of Legends player as Riot reports them right now.</summary>
public record RiotPlayer(
    string Puuid,
    string GameName,
    string TagLine,
    string Region,
    int ProfileIconId,
    long SummonerLevel,
    string Rank)
{
    public string RiotId => $"{GameName}#{TagLine}";
}

public interface IRiotAccountService
{
    /// <summary>Finds a player by Riot ID and checks they have played League of Legends in that region.</summary>
    Task<RiotPlayer> GetPlayerByRiotIdAsync(string gameName, string tagLine, string region, CancellationToken ct = default);

    /// <summary>Refreshes an already linked player by PUUID, which survives Riot ID changes.</summary>
    Task<RiotPlayer> GetPlayerByPuuidAsync(string puuid, string region, CancellationToken ct = default);
}

public class RiotAccountService(
    IRiotGamesApi riotApi,
    IOptions<RiotSettings> settings,
    ILogger<RiotAccountService> logger) : IRiotAccountService
{
    public const string Unranked = "UNRANKED";

    public async Task<RiotPlayer> GetPlayerByRiotIdAsync(string gameName, string tagLine, string region, CancellationToken ct = default)
    {
        (gameName, tagLine) = ParseRiotId(gameName, tagLine);
        var platform = ParsePlatform(region);

        var account = await CallRiot(() => riotApi.AccountV1().GetByRiotIdAsync(AccountRoute(platform), gameName, tagLine, ct));
        if (account == null)
            throw new AppException($"Riot account {gameName}#{tagLine} not found.");

        return await LoadLeaguePlayerAsync(account.Puuid, account.GameName, account.TagLine, platform, ct);
    }

    public async Task<RiotPlayer> GetPlayerByPuuidAsync(string puuid, string region, CancellationToken ct = default)
    {
        var platform = ParsePlatform(region);

        var account = await CallRiot(() => riotApi.AccountV1().GetByPuuidAsync(AccountRoute(platform), puuid, ct));
        if (account == null)
            throw new AppException("Your linked Riot account no longer exists.");

        return await LoadLeaguePlayerAsync(account.Puuid, account.GameName, account.TagLine, platform, ct);
    }

    private async Task<RiotPlayer> LoadLeaguePlayerAsync(string puuid, string gameName, string tagLine, PlatformRoute platform, CancellationToken ct)
    {
        var regionName = platform.ToString().ToLowerInvariant();

        // A Riot account only has a LoL summoner on a platform once it has logged into League (or TFT) there.
        var summoner = await CallRiot(
            () => riotApi.SummonerV4().GetByPUUIDAsync(platform, puuid, ct),
            notFoundMessage: $"{gameName}#{tagLine} has no League of Legends profile in {regionName}. Check the region.");
        if (summoner == null)
            throw new AppException($"{gameName}#{tagLine} has no League of Legends profile in {regionName}. Check the region.");

        // TFT-only players also get a summoner, but only League games earn champion mastery.
        var masteryScore = await CallRiot(() => riotApi.ChampionMasteryV4().GetChampionMasteryScoreByPUUIDAsync(platform, puuid, ct));
        if (masteryScore <= 0)
            throw new AppException($"{gameName}#{tagLine} hasn't played League of Legends in {regionName}.");

        var minLevel = settings.Value.MinSummonerLevel;
        if (minLevel > 0 && summoner.SummonerLevel < minLevel)
            throw new AppException($"{gameName}#{tagLine} must be at least summoner level {minLevel} (currently {summoner.SummonerLevel}).");

        var entries = await CallRiot(() => riotApi.LeagueV4().GetLeagueEntriesByPUUIDAsync(platform, puuid, ct));
        var soloTier = entries?.FirstOrDefault(e => e.QueueType == QueueType.RANKED_SOLO_5x5)?.Tier;
        var rank = soloTier is null or Tier.NONE ? Unranked : soloTier.Value.ToString();

        return new RiotPlayer(puuid, gameName, tagLine, regionName, summoner.ProfileIconId, summoner.SummonerLevel, rank);
    }

    internal static (string GameName, string TagLine) ParseRiotId(string gameName, string tagLine)
    {
        gameName = gameName?.Trim();
        tagLine = tagLine?.Trim().TrimStart('#');
        if (string.IsNullOrEmpty(gameName) || string.IsNullOrEmpty(tagLine))
            throw new AppException("Enter your Riot ID as game name and tag, e.g. Faker#KR1.");
        return (gameName, tagLine);
    }

    internal static PlatformRoute ParsePlatform(string region)
    {
        if (!Enum.TryParse<PlatformRoute>(region?.Trim(), ignoreCase: true, out var platform)
            || !Enum.IsDefined(platform) || platform == PlatformRoute.PBE1)
            throw new AppException($"Unknown region \"{region}\".");
        return platform;
    }

    // account-v1 only serves AMERICAS, ASIA and EUROPE, and any of them can look up any account.
    private static RegionalRoute AccountRoute(PlatformRoute platform) =>
        RouteUtils.ToRegional(platform) switch
        {
            RegionalRoute.AMERICAS => RegionalRoute.AMERICAS,
            RegionalRoute.EUROPE => RegionalRoute.EUROPE,
            _ => RegionalRoute.ASIA,
        };

    /// <summary>Turns Riot API failures into AppExceptions with messages a user can act on.</summary>
    private async Task<T> CallRiot<T>(Func<Task<T>> call, string notFoundMessage = null)
    {
        try
        {
            return await call();
        }
        catch (RiotResponseException ex)
        {
            var status = ex.GetResponse()?.StatusCode;
            if (status == HttpStatusCode.NotFound && notFoundMessage != null)
                throw new AppException(notFoundMessage, ex);

            logger.LogWarning(ex, "Riot API call failed with status {Status}", status);
            throw status switch
            {
                HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden =>
                    new AppException("The server's Riot API key is missing, invalid or expired.", ex),
                HttpStatusCode.TooManyRequests =>
                    new AppException("Riot's API rate limit was reached. Try again in a minute.", ex),
                HttpStatusCode.NotFound =>
                    new AppException("Riot couldn't find that account.", ex),
                _ => new AppException("Riot's API is unavailable right now. Try again later.", ex),
            };
        }
        catch (HttpRequestException ex)
        {
            logger.LogWarning(ex, "Could not reach the Riot API");
            throw new AppException("Couldn't reach Riot's API. Try again later.", ex);
        }
    }
}

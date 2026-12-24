using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Camille.Enums;
using RiftArena.Helpers;
using RiftArena.Models.Contexts;

namespace RiftArena.Models.Services;

/// <summary>
/// Development stand-in for Riot's API, enabled by Riot:UseFake: every Riot ID exists and ownership checks
/// always pass. A tag that starts a tier's name (3+ letters) sets the rank: Ana#GOLD is GOLD, Ana#DIAMO is
/// DIAMOND; any other tag is unranked.
/// </summary>
public class FakeRiotAccountService(RiftArenaContext context) : IRiotAccountService
{
    // Not a starter icon, so it is never the one picked for verification.
    private const int DefaultIconId = 29;
    private const long SummonerLevel = 100;

    public Task<RiotPlayer> GetPlayerByRiotIdAsync(string gameName, string tagLine, string region, CancellationToken ct = default)
    {
        (gameName, tagLine) = RiotAccountService.ParseRiotId(gameName, tagLine);
        var platform = RiotAccountService.ParsePlatform(region);

        // The same Riot ID is always the same account, whatever its casing or region.
        var puuid = $"fake-{gameName}#{tagLine}".ToLowerInvariant();
        return Task.FromResult(new RiotPlayer(puuid, gameName, tagLine, platform.ToString().ToLowerInvariant(),
            DefaultIconId, SummonerLevel, RankFor(tagLine)));
    }

    public async Task<RiotPlayer> GetPlayerByPuuidAsync(string puuid, string region, CancellationToken ct = default)
    {
        var platform = RiotAccountService.ParsePlatform(region);
        var linked = await context.LinkedAccounts.FindAsync([puuid], ct)
            ?? throw new AppException("Your linked Riot account no longer exists.");

        // Act as if the player has equipped the icon they were asked for, so that Verify succeeds.
        return new RiotPlayer(puuid, linked.GameName, linked.TagLine, platform.ToString().ToLowerInvariant(),
            linked.VerificationIconId ?? linked.ProfileIconID, SummonerLevel, RankFor(linked.TagLine));
    }

    private static string RankFor(string tagLine)
    {
        var tier = tagLine.Length < 3
            ? null
            : Enum.GetNames<Tier>().FirstOrDefault(t => t != nameof(Tier.NONE)
                && t.StartsWith(tagLine, StringComparison.OrdinalIgnoreCase));
        return tier ?? RiotAccountService.Unranked;
    }
}

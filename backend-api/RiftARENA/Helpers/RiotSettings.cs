namespace RiftArena.Helpers;

/// <summary>"Riot" configuration section. Set Riot__ApiKey through .env or user-secrets, never in appsettings.</summary>
public class RiotSettings
{
    public string ApiKey { get; set; }

    /// <summary>Minimum summoner level a linked account must have. 0 disables the check.</summary>
    public int MinSummonerLevel { get; set; }

    /// <summary>
    /// Replaces Riot's API with made-up players, so no key or League account is needed. Anyone can then
    /// "verify" any Riot ID, so the app refuses to start with it outside Development.
    /// </summary>
    public bool UseFake { get; set; }
}

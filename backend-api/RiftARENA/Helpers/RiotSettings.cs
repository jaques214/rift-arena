namespace RiftArena.Helpers;

/// <summary>"Riot" configuration section. Set Riot__ApiKey through .env or user-secrets, never in appsettings.</summary>
public class RiotSettings
{
    public string ApiKey { get; set; }

    /// <summary>Minimum summoner level a linked account must have. 0 disables the check.</summary>
    public int MinSummonerLevel { get; set; }
}

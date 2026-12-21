namespace RiftArena.Models;

/// <summary>Body of POST api/Users/vincularConta: the Riot ID (GameName#TagLine) and platform region, e.g. "euw1".</summary>
public class LinkRiotRequest
{
    public string GameName { get; set; }
    public string TagLine { get; set; }
    public string Region { get; set; }
}

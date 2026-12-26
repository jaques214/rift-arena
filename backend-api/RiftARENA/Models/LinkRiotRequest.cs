using System.ComponentModel.DataAnnotations;

namespace RiftArena.Models;

/// <summary>Body of POST api/Users/vincularConta: the Riot ID (GameName#TagLine) and platform region, e.g. "euw1".</summary>
public class LinkRiotRequest
{
    [MaxLength(FieldLengths.RiotGameName)]
    public string GameName { get; set; }
    [MaxLength(FieldLengths.RiotTagLine)]
    public string TagLine { get; set; }
    [MaxLength(FieldLengths.Region)]
    public string Region { get; set; }
}

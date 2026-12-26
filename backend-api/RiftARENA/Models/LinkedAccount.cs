using System.ComponentModel.DataAnnotations;

namespace RiftArena.Models;

public class LinkedAccount
{
    /// <summary>Riot's PUUID: stable across Riot ID changes and regions.</summary>
    [Key]
    public string Puuid { get; set; }
    [MaxLength(FieldLengths.RiotGameName)]
    public string GameName { get; set; }
    [MaxLength(FieldLengths.RiotTagLine)]
    public string TagLine { get; set; }
    /// <summary>Display form of the Riot ID, "GameName#TagLine".</summary>
    [MaxLength(FieldLengths.RiotId)]
    public string Username { get; set; }
    public int ProfileIconID { get; set; }
    public long SummonerLevel  { get; set; }
    /// <summary>Solo/Duo tier (IRON … CHALLENGER), or UNRANKED.</summary>
    [MaxLength(FieldLengths.Rank)]
    public string Rank { get; set; }
    [MaxLength(FieldLengths.Region)]
    public string Region { get; set; }
    public bool Validated { get; set; }
    /// <summary>
    /// The profile icon the player must equip to prove they own the account, picked at random when it is
    /// linked. Null once validated.
    /// </summary>
    public int? VerificationIconId { get; set; }
}

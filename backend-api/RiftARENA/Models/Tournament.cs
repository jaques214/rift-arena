using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Runtime.Serialization;

namespace RiftArena.Models;

// EnumMember names are the JSON values; they match the client's State type.
// The numeric values are what the database stores: don't reorder.
public enum Status
{
    [EnumMember(Value = "PUBLISHED")] Published,
    [EnumMember(Value = "NOT_PUBLISHED")] NotPublished,
    [EnumMember(Value = "CANCELED")] Canceled,
    [EnumMember(Value = "SOON")] Soon,
    [EnumMember(Value = "ONLINE")] Online,
    [EnumMember(Value = "CLOSED")] Closed,
}
public class Tournament
{
    [Key]
    public int TournamentId { get; set; }

    public int NumberOfTeams { get; set; }

    [MaxLength(FieldLengths.TournamentName)]
    public string Name { get; set;}

    [MaxLength(FieldLengths.Description)]
    public string Description { get; set;}

    [RegularExpression(@"^([A-Z]+)$", ErrorMessage = "Rank can only be capital letters")]
    [MaxLength(FieldLengths.Rank)]
    public string Rank { get; set; }

    [MaxLength(FieldLengths.Region)]
    public string Region { get; set; }

    // The winning team's tag.
    [MaxLength(FieldLengths.TeamTag)]
    public string FinalWinner { get; set; }

    public float Prize { get; set; }

    [MaxLength(FieldLengths.Poster)]
    public string Poster { get; set; }

    public virtual List<Team> Stages { get; set; }
    [MaxLength(FieldLengths.Stage)]
    public string Stage {get; set;}
    public virtual List<TournamentStage> FinalStages { get; set; }

    public Status State { get; set; }

    public virtual List<Messages> Chat { get; set; }

    public virtual DateTime Date { get; set; }

    [MaxLength(FieldLengths.Nickname)]
    public string CreatorNickname {get; set; }

    public int MaxTeams {get; set;}

    public virtual List<TeamTournament> TeamTournaments { get; set; }
}
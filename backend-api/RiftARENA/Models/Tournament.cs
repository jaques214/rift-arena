using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Runtime.Serialization;
using Newtonsoft.Json;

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

// As above: JSON names match the client's TournamentFormat type, and the numbers are stored.
public enum TournamentFormat
{
    [EnumMember(Value = "SINGLE_ELIMINATION")] SingleElimination,
    [EnumMember(Value = "ROUND_ROBIN")] RoundRobin,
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

    public TournamentFormat Format { get; set; }

    public virtual List<Messages> Chat { get; set; }

    public virtual DateTime Date { get; set; }

    [MaxLength(FieldLengths.Nickname)]
    public string CreatorNickname {get; set; }

    public int MaxTeams {get; set;}

    public virtual List<TeamTournament> TeamTournaments { get; set; }

    /// <summary>Round robin only; created when the tournament starts.</summary>
    [JsonIgnore]
    public virtual List<Match> Matches { get; set; }

    // Changes on every save, so two requests can't both act on the same state (e.g. finish it twice).
    [Timestamp, JsonIgnore]
    public byte[] Version { get; set; }
}
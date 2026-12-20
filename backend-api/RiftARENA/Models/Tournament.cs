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

    public string Name { get; set;}

    public string Description { get; set;}

    [RegularExpression(@"^([A-Z]+)$", ErrorMessage = "Rank can only be capital letters")]
    public string Rank { get; set; }

    public string Region { get; set; }

    public string FinalWinner { get; set; }

    public float Prize { get; set; }

    public string Poster { get; set; }

    public virtual List<Team> Stages { get; set; }
    public string Stage {get; set;}
    public virtual List<TournamentStage> FinalStages { get; set; }

    public Status State { get; set; }

    public virtual List<Messages> Chat { get; set; }

    public virtual DateTime Date { get; set; }

    public string CreatorNickname {get; set; }

    public int MaxTeams {get; set;}

    public virtual List<TeamTournament> TeamTournaments { get; set; }
}
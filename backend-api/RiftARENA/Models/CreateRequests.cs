using System;
using System.ComponentModel.DataAnnotations;

namespace RiftArena.Models;

// Bodies of the create endpoints. They carry only what a client may choose: binding the entities
// directly let a request add nested records (members, results, chat messages) to the new row.

/// <summary>Body of POST api/Teams/createTeam.</summary>
public class CreateTeamRequest
{
    [Required]
    [MaxLength(FieldLengths.TeamName)]
    public string Name { get; set; }

    [Required]
    [RegularExpression(@"^[A-Z]{3}$", ErrorMessage = "TAG should only have 3 characters and can only be letters")]
    public string Tag { get; set; }

    /// <summary>File name returned by api/Upload.</summary>
    [MaxLength(FieldLengths.Poster)]
    public string Poster { get; set; }
}

/// <summary>Body of POST api/Tournaments/createTournament.</summary>
public class CreateTournamentRequest
{
    [Required]
    [MaxLength(FieldLengths.TournamentName)]
    public string Name { get; set; }

    [MaxLength(FieldLengths.Description)]
    public string Description { get; set; }

    /// <summary>Single elimination if left out.</summary>
    [EnumDataType(typeof(TournamentFormat))]
    public TournamentFormat Format { get; set; }

    /// <summary>4, 8 or 16.</summary>
    public int MaxTeams { get; set; }

    [Required]
    [MaxLength(FieldLengths.Rank)]
    [RegularExpression(@"^([A-Z]+)$", ErrorMessage = "Rank can only be capital letters")]
    public string Rank { get; set; }

    /// <summary>Platform region, e.g. "euw1".</summary>
    [Required]
    [MaxLength(FieldLengths.Region)]
    public string Region { get; set; }

    public DateTime Date { get; set; }

    public float Prize { get; set; }

    /// <summary>File name returned by api/Upload.</summary>
    [MaxLength(FieldLengths.Poster)]
    public string Poster { get; set; }
}

/// <summary>Changes to an unpublished tournament. Fields left out keep their value.</summary>
public class UpdateTournamentRequest
{
    [MaxLength(FieldLengths.TournamentName)]
    public string Name { get; set; }

    [MaxLength(FieldLengths.Description)]
    public string Description { get; set; }

    [EnumDataType(typeof(TournamentFormat))]
    public TournamentFormat? Format { get; set; }

    /// <summary>4, 8 or 16.</summary>
    public int MaxTeams { get; set; }

    [MaxLength(FieldLengths.Rank)]
    [RegularExpression(@"^([A-Z]+)$", ErrorMessage = "Rank can only be capital letters")]
    public string Rank { get; set; }

    /// <summary>Platform region, e.g. "euw1".</summary>
    [MaxLength(FieldLengths.Region)]
    public string Region { get; set; }

    public DateTime Date { get; set; }

    /// <summary>File name returned by api/Upload.</summary>
    [MaxLength(FieldLengths.Poster)]
    public string Poster { get; set; }
}

/// <summary>Who won a match: its team A or its team B.</summary>
public class MatchResultRequest
{
    [Required]
    [EnumDataType(typeof(MatchSide))]
    public MatchSide? Winner { get; set; }
}

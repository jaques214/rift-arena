using System;
using System.ComponentModel.DataAnnotations;

namespace RiftArena.Models;

// Bodies of the create endpoints. They carry only what a client may choose: binding the entities
// directly let a request add nested records (members, results, chat messages) to the new row.

/// <summary>Body of POST api/Teams/createTeam.</summary>
public class CreateTeamRequest
{
    [Required]
    public string Name { get; set; }

    [Required]
    [RegularExpression(@"^[A-Z]{3}$", ErrorMessage = "TAG should only have 3 characters and can only be letters")]
    public string Tag { get; set; }

    /// <summary>File name returned by api/Upload.</summary>
    public string Poster { get; set; }
}

/// <summary>Body of POST api/Tournaments/createTournament.</summary>
public class CreateTournamentRequest
{
    [Required]
    public string Name { get; set; }

    public string Description { get; set; }

    /// <summary>4, 8 or 16.</summary>
    public int MaxTeams { get; set; }

    [Required]
    [RegularExpression(@"^([A-Z]+)$", ErrorMessage = "Rank can only be capital letters")]
    public string Rank { get; set; }

    /// <summary>Platform region, e.g. "euw1".</summary>
    [Required]
    public string Region { get; set; }

    public DateTime Date { get; set; }

    public float Prize { get; set; }

    /// <summary>File name returned by api/Upload.</summary>
    public string Poster { get; set; }
}

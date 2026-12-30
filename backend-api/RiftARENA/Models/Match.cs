using System.ComponentModel.DataAnnotations;

namespace RiftArena.Models;

/// <summary>The two sides of a match. The numeric values are what the database stores: don't reorder.</summary>
public enum MatchSide
{
    A,
    B,
}

/// <summary>One game of a round robin tournament.</summary>
public class Match
{
    [Key]
    public int MatchId { get; set; }

    public int TournamentId { get; set; }
    public virtual Tournament Tournament { get; set; }

    /// <summary>Starts at 1. Playoff rounds carry on from the last regular round.</summary>
    public int Round { get; set; }

    /// <summary>Played only to break a tie for first place; doesn't count towards the points.</summary>
    public bool IsPlayoff { get; set; }

    // Null once the team is deleted. The name and tag stay, so a closed tournament keeps its history.
    // They follow the team's edits until the tournament closes, and are unique within a tournament.
    public int? TeamAId { get; set; }
    public virtual Team TeamA { get; set; }
    [MaxLength(FieldLengths.TeamName)]
    public string TeamAName { get; set; }
    [Required]
    [MaxLength(FieldLengths.TeamTag)]
    public string TeamATag { get; set; }

    public int? TeamBId { get; set; }
    public virtual Team TeamB { get; set; }
    [MaxLength(FieldLengths.TeamName)]
    public string TeamBName { get; set; }
    [Required]
    [MaxLength(FieldLengths.TeamTag)]
    public string TeamBTag { get; set; }

    /// <summary>Null until the match is played.</summary>
    public MatchSide? Winner { get; set; }
}

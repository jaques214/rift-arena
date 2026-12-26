namespace RiftArena.Models;

/// <summary>
/// Longest value each text field accepts. The entities use them as column sizes and the request
/// models as validation limits, so a value that passes validation always fits its column.
/// </summary>
public static class FieldLengths
{
    public const int Nickname = 32;

    // The longest address SMTP allows.
    public const int Email = 254;

    public const int TeamName = 50;

    public const int TeamTag = 3;

    public const int TournamentName = 100;

    public const int Description = 2000;

    public const int Message = 2000;

    // Riot allows 16 characters in a game name and 5 in a tag line; the rest is headroom.
    public const int RiotGameName = 32;
    public const int RiotTagLine = 16;
    // "GameName#TagLine".
    public const int RiotId = RiotGameName + 1 + RiotTagLine;

    // Tiers (IRON … CHALLENGER, UNRANKED) and platform regions ("euw1", "oc1").
    public const int Rank = 20;
    public const int Region = 10;

    // A file name in the image store. New uploads use 32 hex digits and an extension.
    public const int Poster = 255;

    // Number of teams still in the tournament: "16" … "1".
    public const int Stage = 8;
}

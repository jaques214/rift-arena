using System.ComponentModel.DataAnnotations;
using RiftArena.Models.Services;

namespace RiftArena.Models;

/// <summary>Rules for a new password. Existing passwords that break them still log in.</summary>
public static class PasswordPolicy
{
    public const int MinLength = 8;

    // Long enough for any passphrase, short enough that hashing it costs nothing extra.
    public const int MaxLength = 128;

    public const string Message = "Passwords must be 8 to 128 characters.";

    public static void Check(string password)
    {
        if (password.Length is < MinLength or > MaxLength)
            throw new AppException(Message);
    }
}

// Request bodies that carry a plain-text password. They are never persisted:
// the password is only hashed (register) or verified (login).

public class RegisterRequest
{
    [Required]
    [MaxLength(FieldLengths.Nickname)]
    [RegularExpression(@"^([A-Z]{1}[A-Za-z]+(([ ]{0,1}[A-Za-z1-9])+[a-z]*)*)$", ErrorMessage = "Invalid nickname")]
    public string Nickname { get; set; }

    [Required]
    [MaxLength(FieldLengths.Email)]
    [RegularExpression(@"^[a-z._\d]+\@[a-z]+(\.[a-z]+)*$", ErrorMessage = "Invalid email")]
    public string Email { get; set; }

    [Required]
    [StringLength(PasswordPolicy.MaxLength, MinimumLength = PasswordPolicy.MinLength, ErrorMessage = PasswordPolicy.Message)]
    public string Password { get; set; }
}

public class LoginRequest
{
    [Required]
    [StringLength(FieldLengths.Nickname)]
    public string Nickname { get; set; }

    // Only an upper bound: passwords set before the policy may be shorter than its minimum.
    [Required]
    [StringLength(PasswordPolicy.MaxLength)]
    public string Password { get; set; }
}

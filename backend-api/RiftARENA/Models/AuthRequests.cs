using System.ComponentModel.DataAnnotations;

namespace RiftArena.Models;

// Request bodies that carry a plain-text password. They are never persisted:
// the password is only hashed (register) or verified (login).

public class RegisterRequest
{
    [Required]
    [RegularExpression(@"^([A-Z]{1}[A-Za-z]+(([ ]{0,1}[A-Za-z1-9])+[a-z]*)*)$", ErrorMessage = "Invalid nickname")]
    public string Nickname { get; set; }

    [Required]
    [RegularExpression(@"^[a-z._\d]+\@[a-z]+(\.[a-z]+)*$", ErrorMessage = "Invalid email")]
    public string Email { get; set; }

    [Required]
    public string Password { get; set; }
}

public class LoginRequest
{
    [Required]
    public string Nickname { get; set; }

    [Required]
    public string Password { get; set; }
}

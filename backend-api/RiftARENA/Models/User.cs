using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Newtonsoft.Json;

namespace RiftArena.Models;

//Eliminar rank e Tier do model User
public class User
{
    [Key]
    public int UserID { get; set; }
    [RegularExpression(@"^([A-Z]{1}[A-Za-z]+(([ ]{0,1}[A-Za-z1-9])+[a-z]*)*)$", ErrorMessage = "Invalid nickname")]
    [MaxLength(FieldLengths.Nickname)]
    public string Nickname { get; set; }
    [JsonIgnore]  
    public byte[]  PasswordHash { get; set; }
    [JsonIgnore]
    public byte[] PasswordSalt { get; set; }

    [RegularExpression(@"^[a-z._\d]+\@[a-z]+(\.[a-z]+)*$", ErrorMessage = "Invalid email")]
    [MaxLength(FieldLengths.Email)]
    public string Email { get; set; }
    [MaxLength(FieldLengths.RiotId)]
    public string ContaRiot { get; set; }
    public int NumVitoriasTotal { get; set; }
    [ForeignKey("LinkedAccountID")]
    public virtual LinkedAccount LinkedAccount  { get; set; }
    public virtual List<Request> Requests   { get; set; }
    [MaxLength(FieldLengths.TeamTag)]
    public string TeamTag { get; set; }
    [MaxLength(FieldLengths.Poster)]
    public string Poster { get; set; }

    public override string ToString()
    {
        return base.ToString() + ": " + Nickname + ": " + UserID.ToString() + ": " + Email;
    }

}
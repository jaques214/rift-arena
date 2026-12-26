using RiftArena.Models;
using System.ComponentModel.DataAnnotations;

namespace RiftArena.Models;

public class Messages
{
    [Key]
    public int MessageId { get; set; }
    [MaxLength(FieldLengths.Message)]
    public string Message { get; set; }
    public virtual Tournament Tournament { get; set; }
    public int UserID { get; set; }
}
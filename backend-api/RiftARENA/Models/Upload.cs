using System;
using System.ComponentModel.DataAnnotations;

namespace RiftArena.Models;

/// <summary>
/// An image saved through api/Upload. Until a user, team or tournament uses it as its poster it counts
/// against its uploader's quota, and after a day unused it is deleted. Images in the store without a
/// row (the ones in the repository, and uploads from before this table) are never deleted by that.
/// </summary>
public class Upload
{
    [Key]
    [MaxLength(FieldLengths.Poster)]
    public string FileName { get; set; }

    /// <summary>The uploader. Not a foreign key: the row outlives a deleted account until its image is cleaned up.</summary>
    public int UserID { get; set; }

    public DateTime UploadedAt { get; set; }
}

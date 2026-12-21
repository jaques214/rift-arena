using System;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using RiftArena.Models.Contexts;
using RiftArena.Models.Services;

namespace RiftArena.Helpers;

/// <summary>
/// The uploaded poster images (users, teams, tournaments), kept in Resources/Images and served at /Resources/Images.
/// Posters are stored in the database as bare file names in that folder, never as paths.
/// </summary>
public interface IImageStore
{
    /// <summary>Saves an uploaded image under a new random name and returns that name.</summary>
    Task<string> SaveAsync(IFormFile file, CancellationToken ct = default);

    /// <summary>Checks that a poster sent by a client names an image in the store, and returns it. Throws AppException otherwise.</summary>
    string RequireExisting(string fileName);

    /// <summary>
    /// Deletes a poster that has just been replaced or whose owner was deleted, unless another user, team or
    /// tournament still shows it. Call it after SaveChanges, so the database no longer refers to it.
    /// Values that are not a bare file name in the store are ignored.
    /// </summary>
    void DeleteIfUnused(string fileName);
}

public class ImageStore(IWebHostEnvironment env, RiftArenaContext context) : IImageStore
{
    public const long MaxBytes = 5 * 1024 * 1024;

    public const string RequestPath = "/Resources/Images";

    public static string RootFor(IWebHostEnvironment env) => Path.Combine(env.ContentRootPath, "Resources", "Images");

    private readonly string _root = RootFor(env);

    // The file's first bytes decide its type and extension; the client's file name and Content-Type are ignored.
    private static readonly (string Extension, byte[] Prefix, int Offset)[] Signatures =
    [
        (".png", [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A], 0),
        (".jpg", [0xFF, 0xD8, 0xFF], 0),
        (".gif", "GIF87a"u8.ToArray(), 0),
        (".gif", "GIF89a"u8.ToArray(), 0),
        (".webp", "WEBP"u8.ToArray(), 8), // "RIFF", 4-byte size, "WEBP"
    ];

    private static readonly string[] AllowedExtensions = [".png", ".jpg", ".jpeg", ".gif", ".webp"];

    public async Task<string> SaveAsync(IFormFile file, CancellationToken ct = default)
    {
        if (file == null || file.Length == 0)
            throw new AppException("Choose an image to upload.");
        if (file.Length > MaxBytes)
            throw new AppException($"Images can be at most {MaxBytes / (1024 * 1024)} MB.");

        var header = new byte[16];
        int read;
        await using (var input = file.OpenReadStream())
        {
            read = await input.ReadAtLeastAsync(header, header.Length, throwOnEndOfStream: false, ct);
        }

        var extension = DetectExtension(header.AsSpan(0, read))
            ?? throw new AppException("Only PNG, JPEG, GIF and WebP images can be uploaded.");

        Directory.CreateDirectory(_root);
        var fileName = Guid.NewGuid().ToString("N") + extension;

        await using (var output = new FileStream(Path.Combine(_root, fileName), FileMode.CreateNew, FileAccess.Write))
        {
            await file.CopyToAsync(output, ct);
        }

        return fileName;
    }

    public string RequireExisting(string fileName)
    {
        var path = Resolve(fileName);
        if (path == null || !AllowedExtensions.Contains(Path.GetExtension(path).ToLowerInvariant()) || !File.Exists(path))
            throw new AppException("Poster must be an image uploaded through api/Upload.");

        return fileName;
    }

    public void DeleteIfUnused(string fileName)
    {
        var path = Resolve(fileName);
        if (path == null)
            return;

        var inUse = context.Users.Any(u => u.Poster == fileName)
            || context.Teams.Any(t => t.Poster == fileName)
            || context.Tournaments.Any(t => t.Poster == fileName);

        if (!inUse && File.Exists(path))
            File.Delete(path);
    }

    /// <summary>The full path of a bare file name inside the store, or null for anything else (paths, "..", empty).</summary>
    private string Resolve(string fileName)
    {
        if (string.IsNullOrWhiteSpace(fileName)
            || fileName != Path.GetFileName(fileName)
            || fileName is "." or ".."
            || fileName.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0
            || fileName.Contains('\\'))
            return null;

        var root = Path.GetFullPath(_root) + Path.DirectorySeparatorChar;
        var path = Path.GetFullPath(Path.Combine(root, fileName));
        return path.StartsWith(root, StringComparison.Ordinal) ? path : null;
    }

    private static string DetectExtension(ReadOnlySpan<byte> header)
    {
        foreach (var (extension, prefix, offset) in Signatures)
        {
            if (header.Length >= offset + prefix.Length && header.Slice(offset, prefix.Length).SequenceEqual(prefix))
            {
                if (extension == ".webp" && !header[..4].SequenceEqual("RIFF"u8))
                    continue;
                return extension;
            }
        }

        return null;
    }
}

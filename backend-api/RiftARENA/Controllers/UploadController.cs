using System.Security.Claims;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using RiftArena.Helpers;
using RiftArena.Models;

namespace RiftArena.Controllers;

[Route("api/[controller]")]
[ApiController]
public class UploadController(IImageStore images) : ControllerBase
{
    // Room for the multipart boundaries and headers around the image.
    private const long MaxRequestBytes = ImageStore.MaxBytes + 64 * 1024;

    /// <summary>
    /// Método que permite fazer o upload de uma imagem (PNG, JPEG, GIF ou WebP, até 5 MB) para usar como poster.
    /// </summary>
    /// <returns>Nome com que a imagem foi guardada, a enviar como Poster</returns>
    [HttpPost, Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]
    [EnableRateLimiting(RateLimits.Upload)]
    [RequestSizeLimit(MaxRequestBytes)]
    [RequestFormLimits(MultipartBodyLengthLimit = MaxRequestBytes)]
    [ProducesResponseType<UploadResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ErrorResponse>(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Upload(CancellationToken ct)
    {
        // The token was checked against the database (Startup), so this is an existing user's ID.
        var userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier));

        var form = await Request.ReadFormAsync(ct);
        var fileName = await images.SaveAsync(form.Files.Count > 0 ? form.Files[0] : null, userId, ct);

        return Ok(new UploadResponse(fileName));
    }
}

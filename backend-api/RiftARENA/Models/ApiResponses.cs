namespace RiftArena.Models;

// Shapes of the anonymous objects the controllers return, so the OpenAPI document can describe them.
// They serialize to the same JSON as the anonymous objects (camelCase property names).

/// <summary>Body of most 400 responses: <c>{ "message": "..." }</c>.</summary>
public record ErrorResponse(string Message);

/// <summary>Body returned by api/Users/login and api/Users/register.</summary>
public record TokenResponse(string Token);

/// <summary>Body returned by api/Upload: the stored file name.</summary>
public record UploadResponse(string DbPath);

/// <summary>Body returned by api/Users/validarConta.</summary>
public record RiotValidationResponse(string Nickname, string Rank, int ProfileIconID, bool Validated);

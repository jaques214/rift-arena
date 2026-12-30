using System.Collections.Generic;
using System.Linq;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using RiftArena.Models;
using RiftArena.Models.Services;

namespace RiftArena.Helpers;

/// <summary>
/// Turns an AppException thrown anywhere in an action (usually by a service) into
/// 400 Bad Request with <c>{ "message": "..." }</c>, instead of a 500.
/// A save that breaks a unique index becomes 409 Conflict with the same body.
/// So does a save that finds its tournament changed by another request.
/// Other exceptions are left alone and still produce a 500.
/// </summary>
public class AppExceptionFilter : IExceptionFilter
{
    // SQL Server's errors for a duplicate key in a unique index, and in a primary key or unique constraint.
    private const int DuplicateKeyInIndex = 2601;
    private const int DuplicateKeyInConstraint = 2627;

    private const string ChangedMeanwhile = "The tournament changed in the meantime. Reload it and try again.";

    // The services check for these duplicates and explain them. Only two requests at once get past
    // the check; the second then fails here, on the index, and gets the same explanation.
    private static readonly Dictionary<string, string> DuplicateMessages = new()
    {
        ["IX_Users_Nickname"] = "That nickname is already taken.",
        ["IX_Users_LinkedAccountID"] = "This Riot account is already linked to another RiftArena account.",
        ["PK_LinkedAccounts"] = "This Riot account is already linked to another RiftArena account.",
        ["IX_Teams_Name"] = "That team name is already taken.",
        ["IX_Teams_Tag"] = "That team tag is already taken.",
        ["IX_Teams_TeamLeader"] = "You already lead a team.",
        ["IX_Matches_TournamentId_Round_TeamAId_TeamBId"] = ChangedMeanwhile,
    };

    public void OnException(ExceptionContext context)
    {
        switch (context.Exception)
        {
            case AppException ex:
                context.Result = new BadRequestObjectResult(new ErrorResponse(ex.Message));
                context.ExceptionHandled = true;
                break;

            // Only tournaments have a version to check.
            case DbUpdateConcurrencyException:
                context.Result = new ObjectResult(new ErrorResponse(ChangedMeanwhile)) { StatusCode = StatusCodes.Status409Conflict };
                context.ExceptionHandled = true;
                break;

            case DbUpdateException { InnerException: SqlException sql }
                when sql.Number is DuplicateKeyInIndex or DuplicateKeyInConstraint:
                // The message names the index: "... with unique index 'IX_Users_Nickname'. ..."
                var message = DuplicateMessages
                    .Where(d => sql.Message.Contains("'" + d.Key + "'"))
                    .Select(d => d.Value)
                    .FirstOrDefault() ?? "That value is already taken.";
                context.Result = new ObjectResult(new ErrorResponse(message)) { StatusCode = StatusCodes.Status409Conflict };
                context.ExceptionHandled = true;
                break;
        }
    }
}

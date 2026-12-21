using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using RiftArena.Models;
using RiftArena.Models.Services;

namespace RiftArena.Helpers;

/// <summary>
/// Turns an AppException thrown anywhere in an action (usually by a service) into
/// 400 Bad Request with <c>{ "message": "..." }</c>, instead of a 500.
/// Other exceptions are left alone and still produce a 500.
/// </summary>
public class AppExceptionFilter : IExceptionFilter
{
    public void OnException(ExceptionContext context)
    {
        if (context.Exception is not AppException ex)
            return;

        context.Result = new BadRequestObjectResult(new ErrorResponse(ex.Message));
        context.ExceptionHandled = true;
    }
}

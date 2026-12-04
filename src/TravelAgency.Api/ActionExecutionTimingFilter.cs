using System.Diagnostics;
using Microsoft.AspNetCore.Mvc.Filters;

namespace TravelAgency.Api.Filters;

public sealed class ActionExecutionTimingFilter(ILogger<ActionExecutionTimingFilter> logger) : IAsyncActionFilter
{
    public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
    {
        var sw = Stopwatch.StartNew();
        var controller = context.Controller.GetType().Name;
        logger.LogInformation("Starting controller action {Controller}.{Action}", controller, context.ActionDescriptor.DisplayName);

        var result = await next();

        context.HttpContext.Response.Headers["X-Action-Time-Ms"] = sw.ElapsedMilliseconds.ToString();
        if (result.Exception is null)
            logger.LogInformation("Completed {Controller} in {ElapsedMs} ms", controller, sw.ElapsedMilliseconds);
    }
}

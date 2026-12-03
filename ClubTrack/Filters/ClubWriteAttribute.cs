using ClubTrack.Data;
using ClubTrack.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.Data.SqlClient;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using IsolationLevel = System.Data.IsolationLevel;

namespace ClubTrack.Filters;

[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method)]
internal sealed class ClubWriteAttribute : Attribute, IAsyncActionFilter
{
    public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
    {
        var db = context.HttpContext.RequestServices.GetRequiredService<ClubDatabase>();
        var ct = context.HttpContext.RequestAborted;
        ActionExecutedContext? completed = null;
        try
        {
            await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
            completed = await next();
            if (completed.Exception is { } failure && !completed.ExceptionHandled)
            {
                if (FailureResult(failure) is { } response)
                {
                    completed.Result = response;
                    completed.ExceptionHandled = true;
                }
                return;
            }

            if (completed.Canceled) return;
            await db.SaveChangesAsync(ct);
            await transaction.CommitAsync(ct);
        }
        catch (Exception failure)
        {
            var response = FailureResult(failure);
            if (response is null) throw;
            if (completed is null) context.Result = response;
            else completed.Result = response;
        }
    }

    private static ObjectResult? FailureResult(Exception failure)
    {
        if (failure is Rule rule)
        {
            var body = new Dictionary<string, string> { ["error"] = rule.Message };
            if (rule.Code is { } code) body["code"] = code;
            if (rule.Field is { } field) body["field"] = field;
            return new ObjectResult(body) { StatusCode = rule.Status };
        }

        var cause = failure is DbUpdateException { InnerException: { } inner } ? inner : failure;
        if (failure is DbUpdateConcurrencyException
            || cause is SqlException { Number: 1205 or 2601 or 2627 or 547 or >= 51001 and <= 51009 }
            || cause is SqliteException { SqliteErrorCode: 5 or 6 or 19 })
        {
            return new ConflictObjectResult(new
            {
                error = "The record conflicts with existing data or a simultaneous change. Refresh and try again."
            });
        }

        return null;
    }
}

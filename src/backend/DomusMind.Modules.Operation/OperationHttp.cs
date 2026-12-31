using System.Text.Json;
using System.Text.Json.Serialization.Metadata;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Modules.Operation;

/// <summary>Turns a refusal into a status code and reads node bodies. Handlers never decide HTTP; endpoints stay thin.</summary>
internal static class OperationHttp
{
    public const string NodeIdItem = "operation.node-id";
    public const string FingerprintItem = "operation.certificate-fingerprint";

    public static async Task<IResult> Run(Func<Task<IResult>> action, string? concurrencyCode = null)
    {
        try
        {
            return await action();
        }
        catch (OperationException exception)
        {
            return Results.Json(new { code = exception.Code }, statusCode: StatusOf(exception.Code));
        }
        catch (DbUpdateConcurrencyException) when (concurrencyCode is not null)
        {
            return Results.Json(new { code = concurrencyCode }, statusCode: StatusCodes.Status409Conflict);
        }
    }

    public static int StatusOf(string code) => code switch
    {
        OperationCodes.ApplicationNotFound or OperationCodes.PreparationNotFound or OperationCodes.ExecutionNotFound or OperationCodes.NodeNotFound or OperationCodes.HomeNotFound or OperationCodes.HomeEntityNotFound or OperationCodes.GrantNotFound or OperationCodes.RequestNotFound
            or OperationCodes.UnknownCapability or OperationCodes.RecipeNotFound
            or OperationCodes.ConfirmationNotFound => StatusCodes.Status404NotFound,
        OperationCodes.ApplicationChanged or OperationCodes.PreparationChanged or OperationCodes.ExecutionLeaseConflict or OperationCodes.HomeAlreadyAssigned or OperationCodes.HomeRevisionChanged or OperationCodes.HomeConfigurationMissing
            or OperationCodes.HomeConnectionAlreadyRegistered or OperationCodes.NodeNameTaken or OperationCodes.ReviewDoesNotMatchDefinition or OperationCodes.ConfirmationDoesNotMatch
            or OperationCodes.RecipePlanNeeded or OperationCodes.RecipeNotApproved or OperationCodes.RecipeBusy or OperationCodes.ConfirmationUsed or OperationCodes.ConfirmationNotLive or OperationCodes.DisclosureNotAcknowledged => StatusCodes.Status409Conflict,
        OperationCodes.ApplicationForbidden or OperationCodes.PreparationForbidden or OperationCodes.EnrolmentTokenInvalid or OperationCodes.NodeDisabled or OperationCodes.NodeNotEnabled
            or OperationCodes.CertificateBoundToAnotherNode or OperationCodes.GrantNotUsable or OperationCodes.CanOnlyObserve or OperationCodes.NotAManager => StatusCodes.Status403Forbidden,
        OperationCodes.HomeAreaSuggestionsUnavailable => StatusCodes.Status503ServiceUnavailable,
        _ => StatusCodes.Status400BadRequest
    };

    public static Guid NodeId(HttpContext context) =>
        context.Items.TryGetValue(NodeIdItem, out var value) && value is Guid id
            ? id
            : throw new InvalidOperationException("The node route ran without a mapped node.");

    public static string Fingerprint(HttpContext context) =>
        context.Items.TryGetValue(FingerprintItem, out var value) && value is string fingerprint
            ? fingerprint
            : throw new InvalidOperationException("The node route ran without a client certificate.");

    /// <summary>Reads a node body with the protocol's source-generated JSON. Unknown members are refused. Returns null on malformed input.</summary>
    public static async Task<T?> ReadNodeBody<T>(HttpRequest request, JsonTypeInfo<T> typeInfo, CancellationToken cancellationToken,
        int? maximumBytes = null)
        where T : class
    {
        if (maximumBytes is { } maximum)
        {
            if (request.ContentLength > maximum) return null;
            if (request.HttpContext.Features.Get<IHttpMaxRequestBodySizeFeature>() is { IsReadOnly: false } limit)
                limit.MaxRequestBodySize = maximum;
        }
        try
        {
            return await JsonSerializer.DeserializeAsync(request.Body, typeInfo, cancellationToken);
        }
        catch (JsonException)
        {
            return null;
        }
    }

    public static string Reviewer(System.Security.Claims.ClaimsPrincipal user) =>
        user.Identity?.Name ?? user.FindFirst("sub")?.Value ?? OperationPolicies.OperatorRole;
}

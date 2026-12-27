using DomusMind.Agents.Contracts;
using DomusMind.Application.Abstractions.Messaging;
using DomusMind.Application.Abstractions.Security;
using DomusMind.Modules.Platform.Agents;
using DomusMind.Modules.Platform.Persistence;
using DomusMind.Modules.Platform.Queue;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Modules.Platform.Skills;

/// <summary>Shows an operator the exact reviewed revision and the verifier's case verdicts.</summary>
internal static class GetSkillVersionReview
{
    public static void MapEndpoint(IEndpointRouteBuilder routes) =>
        routes.MapGet("/api/platform/skill-versions/{versionId:guid}/review", async (
                Guid versionId, string? digest, HttpContext http, IQueryDispatcher dispatcher, CancellationToken cancellationToken) =>
            {
                http.Response.Headers.CacheControl = "no-store";
                return (await dispatcher.Dispatch(new Query(versionId, digest), cancellationToken)).ToHttp(Results.Ok);
            })
            .RequireAuthorization()
            .WithTags("Platform skills")
            .Produces<SkillVersionReviewResponse>(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status400BadRequest)
            .Produces(StatusCodes.Status401Unauthorized)
            .Produces(StatusCodes.Status403Forbidden)
            .Produces(StatusCodes.Status404NotFound);

    internal sealed record Query(Guid VersionId, string? Digest) : IQuery<CallResult<SkillVersionReviewResponse>>;

    internal sealed class Handler(PlatformDbContext db, ICurrentUser currentUser, IPlatformOperators operators)
        : IQueryHandler<Query, CallResult<SkillVersionReviewResponse>>
    {
        public async Task<CallResult<SkillVersionReviewResponse>> Handle(Query query, CancellationToken cancellationToken)
        {
            if (currentUser.UserId is not { } user) return CallResult<SkillVersionReviewResponse>.Failed(CallStatus.Unauthorized);
            if (!operators.IsOperator(user)) return CallResult<SkillVersionReviewResponse>.Failed(CallStatus.Forbidden);
            if (!SkillReview.IsValidDigest(query.Digest)) return CallResult<SkillVersionReviewResponse>.Failed(CallStatus.Invalid);

            var notice = await db.OperatorNotices.AsNoTracking().Where(n => n.VersionId == query.VersionId && n.Sha256 == query.Digest &&
                    (n.Kind == OperatorNoticeKinds.SkillWaiting || n.Kind == OperatorNoticeKinds.SkillAutoActivated))
                .OrderByDescending(n => n.CreatedAt).FirstOrDefaultAsync(cancellationToken);
            if (notice is null) return CallResult<SkillVersionReviewResponse>.Failed(CallStatus.NotFound);

            var match = SkillReview.ReviewMatch(notice.VersionId, notice.Sha256);
            var completed = await db.WorkItems.AsNoTracking().Where(w => w.Agent == notice.Skill && w.Kind == SkillWorkKinds.Proposal &&
                    w.Status == WorkStatus.Completed && w.Outcome != null && EF.Functions.JsonContains(w.Outcome, match))
                .OrderByDescending(w => w.CompletedAt)
                .Select(w => new { w.Payload, w.Outcome })
                .FirstOrDefaultAsync(cancellationToken);
            if (completed is null) return CallResult<SkillVersionReviewResponse>.Failed(CallStatus.NotFound);

            var proposal = SkillWorkPayload.Read(completed.Payload);
            var review = SkillReview.ReadOutcome(completed.Outcome!);
            if (!SkillReview.Matches(proposal, notice, review))
                return CallResult<SkillVersionReviewResponse>.Failed(CallStatus.NotFound);

            return CallResult<SkillVersionReviewResponse>.Ok(new(
                review.VersionId, review.Digest, proposal.Skill, proposal.Format!, proposal.Content!, proposal.Summary!,
                review.Reach, review.Reasons, review.VerifierVersion, review.ActiveDigest, review.AllPass, review.NoWorse, review.Cases));
        }
    }
}

internal sealed record SkillVersionReviewResponse(
    Guid VersionId, string Digest, string Skill, string Format, string Content, string Summary, string Reach,
    IReadOnlyList<string> Reasons, string VerifierVersion, string ActiveDigest, bool AllPass, bool NoWorse,
    IReadOnlyList<SkillReviewCase> Cases);

using System.Net;
using DomusMind.Application.Abstractions.Messaging;
using DomusMind.Modules.Platform.Contracts;
using FluentAssertions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.Controllers;
using Microsoft.AspNetCore.Routing;
using Microsoft.AspNetCore.Routing.Patterns;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.OpenApi.Models;

namespace DomusMind.Api.Tests.Guardrails;

/// <summary>Each guardrail is given a deliberate violation and must report it (ADR-0024 decision 3). None of this needs a database.</summary>
public sealed class GuardrailsCanFailTests
{
    private sealed class FixtureController
    {
        public void NewAction() { }
    }

    internal sealed record Question : IQuery<int>;

    internal sealed record Order : ICommand<int>;

    internal sealed class QuestionHandler : IQueryHandler<Question, int>
    {
        public Task<int> Handle(Question query, CancellationToken cancellationToken) => Task.FromResult(1);
    }

    internal sealed class HandlerOfTwo : IQueryHandler<Question, int>, ICommandHandler<Order, int>
    {
        public Task<int> Handle(Question query, CancellationToken cancellationToken) => Task.FromResult(1);

        public Task<int> Handle(Order command, CancellationToken cancellationToken) => Task.FromResult(1);
    }

    [Fact]
    public void A_message_without_a_handler_or_with_two_is_reported()
    {
        var services = new ServiceCollection();
        CompositionGuardrails.WronglyRegistered([typeof(Question)], [.. services]).Should().ContainSingle().Which.Should().EndWith("has 0 handlers");

        services.AddScoped<IQueryHandler<Question, int>, QuestionHandler>();
        CompositionGuardrails.WronglyRegistered([typeof(Question)], [.. services]).Should().BeEmpty();

        services.AddScoped<IQueryHandler<Question, int>, QuestionHandler>();
        CompositionGuardrails.WronglyRegistered([typeof(Question)], [.. services]).Should().ContainSingle().Which.Should().EndWith("has 2 handlers");
    }

    private sealed class Row
    {
        public int Id { get; init; }
    }

    private sealed class BorrowingContext(DbContextOptions options) : DbContext(options)
    {
        private const string Neighbour = "family";

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.HasDefaultSchema("inbox");
            modelBuilder.Entity<Row>().ToTable("inbox_items", Neighbour);
        }
    }

    [Fact]
    public void A_table_in_the_schema_of_another_module_is_reported()
    {
        using var context = new BorrowingContext(new DbContextOptionsBuilder().UseNpgsql("Host=unused").Options);

        CompositionGuardrails.ForeignTables("InboxDbContext", "inbox", context.Model).Should().Equal("InboxDbContext maps family.inbox_items");
        CompositionGuardrails.ForeignTables("FamilyDbContext", "family", context.Model).Should().BeEmpty();
    }

    [Theory]
    [InlineData("app.Map(\"/api/debug\", branch => branch.Run(Answer));", true)]
    [InlineData("app.MapWhen(context => true, Branch);", true)]
    [InlineData("app.Run(async context => await context.Response.WriteAsync(secret));", true)]
    [InlineData("app.Run();", false)]
    [InlineData("routes.MapGet(\"/api/x\", () => 1);", false)]
    public void A_middleware_branch_is_recognised(string source, bool branch) =>
        CompositionGuardrails.BranchesThePipeline(source).Should().Be(branch);

    private sealed class QueryingContext(DbContextOptions options) : DbContext(options)
    {
        protected override void OnModelCreating(ModelBuilder modelBuilder) =>
            modelBuilder.Entity<Row>().HasNoKey().ToSqlQuery("SELECT 1 AS \"Id\" FROM family.family_members");
    }

    [Fact]
    public void A_mapped_SQL_query_is_reported()
    {
        using var context = new QueryingContext(new DbContextOptionsBuilder().UseNpgsql("Host=unused").Options);

        CompositionGuardrails.ForeignTables("InboxDbContext", "inbox", context.Model).Should().Contain("InboxDbContext reads Row with its own SQL");
    }

    [Fact]
    public void A_handler_of_two_use_cases_is_counted_by_its_interfaces()
    {
        CompositionGuardrails.HandledMessages(typeof(HandlerOfTwo)).Should().Be(2);
        CompositionGuardrails.HandledMessages(typeof(QuestionHandler)).Should().Be(1);
    }

    [Fact]
    public void A_new_controller_action_is_reported_against_the_known_list()
    {
        var action = new ControllerActionDescriptor
        {
            ControllerName = "Fixture",
            MethodInfo = typeof(FixtureController).GetMethod(nameof(FixtureController.NewAction))!,
        };
        var actual = CompositionGuardrails.ControllerActionSubjects([action]).ToArray();
        var known = new[] { new KnownViolations.Entry("controller-action", "Fixture.ExistingAction", "#574", "fixture") };

        var result = KnownViolations.Compare("controller-action", actual, known);

        result.Added.Should().Equal("Fixture.NewAction");
        result.Resolved.Should().Equal("Fixture.ExistingAction");
    }

    private static RouteEndpoint Endpoint(string pattern, params object[] metadata) =>
        new(_ => Task.CompletedTask, RoutePatternFactory.Parse(pattern), 0, new EndpointMetadataCollection(metadata), null);

    [Fact]
    public void An_agent_route_needs_a_tool_or_a_reason()
    {
        CompositionGuardrails.IsAgentRoute(Endpoint("api/agent/shopping/read")).Should().BeTrue("a controller writes its route without the first slash");
        CompositionGuardrails.IsAgentRoute(Endpoint("/api/agent-requests")).Should().BeFalse();
        CompositionGuardrails.IsAgentRoute(Endpoint("/api/elsewhere", new AuthorizeAttribute("AgentHostWork"))).Should().BeTrue();
        CompositionGuardrails.DeclaresNoTool(Endpoint("/api/agent/x")).Should().BeTrue();
        CompositionGuardrails.DeclaresNoTool(Endpoint("/api/agent/x", new AgentToolExemption(" "))).Should().BeTrue();
        CompositionGuardrails.DeclaresNoTool(Endpoint("/api/agent/x", new AgentToolRequirement("read_x"))).Should().BeFalse();
    }

    [Theory]
    [InlineData(AccessMatrix.Member)]
    [InlineData(AccessMatrix.Owner)]
    [InlineData(AccessMatrix.Unreviewed)]
    [InlineData(AccessMatrix.Agent)]
    [InlineData(AccessMatrix.Operator)]
    public void An_open_endpoint_fits_only_the_public_audience(string audience)
    {
        AccessGuardrails.Fits(Endpoint("/open"), audience).Should().BeFalse();
        AccessGuardrails.Fits(Endpoint("/open", new AuthorizeAttribute(), new AllowAnonymousAttribute()), audience).Should().BeFalse();
        AccessGuardrails.Fits(Endpoint("/open"), AccessMatrix.Public).Should().BeTrue();
    }

    [Fact]
    public void A_policy_must_be_the_one_of_the_audience()
    {
        AccessGuardrails.Fits(Endpoint("/x", new AuthorizeAttribute()), AccessMatrix.Operator).Should().BeFalse("any signed-in member would pass");
        AccessGuardrails.Fits(Endpoint("/x", new AuthorizeAttribute("AgentHostWork")), AccessMatrix.Member).Should().BeFalse();
        AccessGuardrails.Fits(Endpoint("/x", new AuthorizeAttribute()), AccessMatrix.Public).Should().BeFalse("the declaration would be out of date");
    }

    [Theory]
    [InlineData(HttpStatusCode.OK, false)]
    [InlineData(HttpStatusCode.Conflict, false)]
    [InlineData(HttpStatusCode.BadRequest, false)]
    [InlineData(HttpStatusCode.InternalServerError, false)]
    [InlineData(HttpStatusCode.Forbidden, true)]
    [InlineData(HttpStatusCode.NotFound, true)]
    public void Only_a_refusal_counts_as_one(HttpStatusCode status, bool refusal) =>
        AccessCases.IsRefusal(new HttpResponseMessage(status)).Should().Be(refusal);

    [Theory]
    [InlineData("/oauth/login?returnUrl=x", true)]
    [InlineData("http://localhost/api/session/login", true)]
    [InlineData("/agenda", false)]
    public void Only_a_redirect_to_sign_in_refuses_an_anonymous_caller(string target, bool refusal) =>
        AccessGuardrails.SendsToSignIn(new HttpResponseMessage(HttpStatusCode.Redirect) { Headers = { Location = new Uri(target, UriKind.RelativeOrAbsolute) } })
            .Should().Be(refusal);

    [Theory]
    [InlineData("GET /x | everybody | #1")]
    [InlineData("GET /x | member")]
    [InlineData("GET /x | member | ")]
    public void A_declaration_needs_a_known_audience_and_a_source(string line) =>
        FluentActions.Invoking(() => AccessMatrix.Parse([line])).Should().Throw<FormatException>();

    [Fact]
    public void An_endpoint_is_declared_once() =>
        FluentActions.Invoking(() => AccessMatrix.Parse(["GET /x | member | A", "GET /x | public | B"])).Should().Throw<FormatException>();

    [Fact]
    public void An_operation_without_declared_responses_is_reported()
    {
        var silent = new OpenApiOperation { Responses = new OpenApiResponses { ["200"] = new OpenApiResponse() } };
        var declared = new OpenApiOperation { Responses = new OpenApiResponses { ["204"] = new OpenApiResponse() } };
        var document = new OpenApiDocument
        {
            Paths = new OpenApiPaths
            {
                ["/x"] = new OpenApiPathItem { Operations = { [OperationType.Get] = silent, [OperationType.Delete] = declared } },
            },
        };

        ApiContractGuardrail.WithoutDeclaredResponses(document).Should().Equal("GET /x");
    }

    [Fact]
    public void A_route_is_hidden_if_its_verb_is_missing_from_the_contract()
    {
        var get = new OpenApiOperation();
        var document = new OpenApiDocument
        {
            Paths = new OpenApiPaths
            {
                ["/api/items/{id}"] = new OpenApiPathItem { Operations = { [OperationType.Get] = get } },
            },
        };

        var route = "/api/items/{id:guid}";
        ApiContractGuardrail.OperationOf(document, Endpoint(route, new HttpMethodMetadata(["GET"]))).Should().BeSameAs(get);
        ApiContractGuardrail.OperationOf(document, Endpoint(route, new HttpMethodMetadata(["DELETE"]))).Should().BeNull();
    }

    [Fact]
    public void The_versioned_contract_catches_an_unreviewed_response_change()
    {
        const string expected = "POST /api/items -> 201: Item\n";
        const string changed = "POST /api/items -> 204:\n";

        ApiContractGuardrail.VerifyReference(expected, expected);
        FluentActions.Invoking(() => ApiContractGuardrail.VerifyReference(changed, expected))
            .Should().Throw<Exception>().WithMessage("*contract gained these lines*");
        FluentActions.Invoking(() => ApiContractGuardrail.VerifyReference(string.Empty, expected))
            .Should().Throw<Exception>().WithMessage("*contract lost these lines*");
    }

    [Fact]
    public void A_route_is_filled_with_the_household_and_fresh_values()
    {
        var household = Guid.NewGuid();
        var path = AccessGuardrails.Fill(Endpoint("api/families/{familyId:guid}/plans/{id:guid}/reminders/{minutesBefore:int}"), household);

        path.Should().StartWith($"/api/families/{household}/plans/").And.EndWith("/reminders/1").And.NotContain("{");
    }
}

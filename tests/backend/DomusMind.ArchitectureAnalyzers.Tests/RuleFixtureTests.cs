using DomusMind.ArchitectureAnalyzers;

namespace DomusMind.ArchitectureAnalyzers.Tests;

/// <summary>Positive (diagnostic reported) and negative (clean) fixtures for each rule of ADR-0024.</summary>
public sealed class RuleFixtureTests
{
    private const string Module = "DomusMind.Modules.Tasks";

    private const string Usings = """
        using System.Threading;
        using System.Threading.Tasks;
        using DomusMind.Application.Abstractions.Messaging;
        using DomusMind.Domain.Abstractions;
        using Microsoft.AspNetCore.Mvc;
        """;

    // ---- DMARCH001: messages and handlers not public, handlers internal sealed ----

    [Fact]
    public async Task Dmarch001_PublicCommand_IsReported()
    {
        var ids = await AnalyzerHarness.RunAsync<MessageAndHandlerVisibilityAnalyzer>(Module, Usings + """
            public sealed record CreateTaskCommand(string Title) : ICommand<int>;
            """);
        ids.Should().Equal(ArchitectureRules.MessagesAndHandlersInternal);
    }

    [Fact]
    public async Task Dmarch001_PublicQuery_IsReported()
    {
        var ids = await AnalyzerHarness.RunAsync<MessageAndHandlerVisibilityAnalyzer>(Module, Usings + """
            public sealed record GetTaskQuery(int Id) : IQuery<string>;
            """);
        ids.Should().Equal(ArchitectureRules.MessagesAndHandlersInternal);
    }

    [Fact]
    public async Task Dmarch001_InternalHandlerNotSealed_IsReported()
    {
        var ids = await AnalyzerHarness.RunAsync<MessageAndHandlerVisibilityAnalyzer>(Module, Usings + """
            internal sealed record CreateTaskCommand(string Title) : ICommand<int>;
            internal class CreateTaskHandler : ICommandHandler<CreateTaskCommand, int>
            { public Task<int> Handle(CreateTaskCommand command, CancellationToken ct) => Task.FromResult(1); }
            """);
        ids.Should().Equal(ArchitectureRules.MessagesAndHandlersInternal);
    }

    [Fact]
    public async Task Dmarch001_PublicSealedHandler_IsReported()
    {
        var ids = await AnalyzerHarness.RunAsync<MessageAndHandlerVisibilityAnalyzer>(Module, Usings + """
            internal sealed record GetTaskQuery(int Id) : IQuery<string>;
            public sealed class GetTaskHandler : IQueryHandler<GetTaskQuery, string>
            { Task<string> IQueryHandler<GetTaskQuery, string>.Handle(GetTaskQuery query, CancellationToken ct) => Task.FromResult(""); }
            """);
        ids.Should().Equal(ArchitectureRules.MessagesAndHandlersInternal);
    }

    [Fact]
    public async Task Dmarch001_InternalSealedMessagesAndHandlers_AreClean()
    {
        var ids = await AnalyzerHarness.RunAsync<MessageAndHandlerVisibilityAnalyzer>(Module, Usings + """
            internal sealed record CreateTaskCommand(string Title) : ICommand<int>;
            internal sealed class CreateTaskHandler : ICommandHandler<CreateTaskCommand, int>
            { public Task<int> Handle(CreateTaskCommand command, CancellationToken ct) => Task.FromResult(1); }
            """);
        ids.Should().BeEmpty();
    }

    [Fact]
    public async Task Dmarch001_OutsideModuleAssembly_IsNotApplied()
    {
        var ids = await AnalyzerHarness.RunAsync<MessageAndHandlerVisibilityAnalyzer>("DomusMind.Application", Usings + """
            public sealed record CreateTaskCommand(string Title) : ICommand<int>;
            """);
        ids.Should().BeEmpty();
    }

    [Fact]
    public async Task Dmarch001_NestedPublicCommandAndHandlerInUseCaseClass_AreReported()
    {
        var ids = await AnalyzerHarness.RunAsync<MessageAndHandlerVisibilityAnalyzer>(Module, Usings + """
            public static class CreateEntry
            {
                public sealed record Command(string Title) : ICommand<int>;
                public sealed class Handler : ICommandHandler<Command, int>
                { public Task<int> Handle(Command command, CancellationToken ct) => Task.FromResult(1); }
            }
            """);
        ids.Should().Equal(ArchitectureRules.MessagesAndHandlersInternal, ArchitectureRules.MessagesAndHandlersInternal);
    }

    [Fact]
    public async Task Dmarch001_NestedPublicInInternalUseCaseClass_IsClean()
    {
        var ids = await AnalyzerHarness.RunAsync<MessageAndHandlerVisibilityAnalyzer>(Module, Usings + """
            internal static class CreateEntry
            {
                public sealed record Command(string Title) : ICommand<int>;
                internal sealed class Handler : ICommandHandler<Command, int>
                { public Task<int> Handle(Command command, CancellationToken ct) => Task.FromResult(1); }
            }
            """);
        ids.Should().BeEmpty();
    }

    [Fact]
    public async Task Dmarch001_NestedNotSealedHandlerInInternalUseCaseClass_IsReported()
    {
        var ids = await AnalyzerHarness.RunAsync<MessageAndHandlerVisibilityAnalyzer>(Module, Usings + """
            internal static class CreateEntry
            {
                internal sealed record Command(string Title) : ICommand<int>;
                internal class Handler : ICommandHandler<Command, int>
                { public Task<int> Handle(Command command, CancellationToken ct) => Task.FromResult(1); }
            }
            """);
        ids.Should().Equal(ArchitectureRules.MessagesAndHandlersInternal);
    }

    [Fact]
    public async Task Dmarch001_NestedInternalSealedInInternalUseCaseClass_IsClean()
    {
        var ids = await AnalyzerHarness.RunAsync<MessageAndHandlerVisibilityAnalyzer>(Module, Usings + """
            internal static class CreateEntry
            {
                internal sealed record Command(string Title) : ICommand<int>;
                internal sealed class Handler : ICommandHandler<Command, int>
                { public Task<int> Handle(Command command, CancellationToken ct) => Task.FromResult(1); }
            }
            """);
        ids.Should().BeEmpty();
    }

    [Fact]
    public async Task Dmarch003_NestedPublicEntityInPublicClass_IsReported()
    {
        var ids = await AnalyzerHarness.RunAsync<DomainEntityVisibilityAnalyzer>(Module, Usings + """
            public static class Holder { public sealed class Task : Entity<int> { } }
            """);
        ids.Should().Equal(ArchitectureRules.DomainEntitiesNotPublic);
    }

    [Fact]
    public async Task Dmarch004_PublicDelegateAndGenericConstraint_AreReported()
    {
        var domain = AnalyzerHarness.BuildDependency("DomusMind.Domain", "namespace DomusMind.Domain.Tasks { public class Item { } }");
        var delegateIds = await AnalyzerHarness.RunAsync<DomainTypeExposureAnalyzer>("DomusMind.Contracts",
            "public delegate DomusMind.Domain.Tasks.Item Make();", domain);
        delegateIds.Should().Equal(ArchitectureRules.NoDomainTypeInApiSurface);

        var constraintIds = await AnalyzerHarness.RunAsync<DomainTypeExposureAnalyzer>("DomusMind.Contracts",
            "public sealed class Box<T> where T : DomusMind.Domain.Tasks.Item { }", domain);
        constraintIds.Should().Equal(ArchitectureRules.NoDomainTypeInApiSurface);
    }

    [Fact]
    public async Task Dmarch004_McpAssemblyIsAnApiSurface()
    {
        var domain = AnalyzerHarness.BuildDependency("DomusMind.Domain", "namespace DomusMind.Domain.Tasks { public class Item { } }");
        var ids = await AnalyzerHarness.RunAsync<DomainTypeExposureAnalyzer>("DomusMind.Mcp",
            "public sealed class Tool { public DomusMind.Domain.Tasks.Item Get() => null!; }", domain);
        ids.Should().Equal(ArchitectureRules.NoDomainTypeInApiSurface);
    }

    [Fact]
    public async Task Harness_RejectsFixturesThatDoNotCompile()
    {
        var act = () => AnalyzerHarness.RunAsync<MessageAndHandlerVisibilityAnalyzer>(Module, "internal sealed class X : Missing { }");
        await act.Should().ThrowAsync<Exception>();
    }

    // ---- DMARCH002: modules reference other modules only through .Contracts ----

    private const string OtherModuleSource = "namespace Family { public sealed class Marker { } }";

    [Fact]
    public async Task Dmarch002_ReferenceToOtherModuleImplementation_IsReported()
    {
        var family = AnalyzerHarness.BuildDependency("DomusMind.Modules.Family", OtherModuleSource);
        var ids = await AnalyzerHarness.RunAsync<ModuleReferenceAnalyzer>(Module, "internal sealed class A { }", family);
        ids.Should().Equal(ArchitectureRules.ModuleReferencesOnlyContracts);
    }

    [Fact]
    public async Task Dmarch002_ReferenceToOtherModuleContracts_IsClean()
    {
        var contracts = AnalyzerHarness.BuildDependency("DomusMind.Modules.Family.Contracts", OtherModuleSource);
        var ids = await AnalyzerHarness.RunAsync<ModuleReferenceAnalyzer>(Module, "internal sealed class A { }", contracts);
        ids.Should().BeEmpty();
    }

    [Fact]
    public async Task Dmarch002_ReferenceToOwnContracts_IsClean()
    {
        var own = AnalyzerHarness.BuildDependency("DomusMind.Modules.Tasks.Contracts", OtherModuleSource);
        var ids = await AnalyzerHarness.RunAsync<ModuleReferenceAnalyzer>(Module, "internal sealed class A { }", own);
        ids.Should().BeEmpty();
    }

    [Fact]
    public async Task Dmarch002_LayerProject_IsNotApplied()
    {
        var family = AnalyzerHarness.BuildDependency("DomusMind.Modules.Family", OtherModuleSource);
        var ids = await AnalyzerHarness.RunAsync<ModuleReferenceAnalyzer>("DomusMind.Api", "internal sealed class A { }", family);
        ids.Should().BeEmpty();
    }

    // ---- DMARCH003: domain entities and aggregates not public outside their module ----

    [Fact]
    public async Task Dmarch003_PublicAggregate_IsReported()
    {
        var ids = await AnalyzerHarness.RunAsync<DomainEntityVisibilityAnalyzer>(Module, Usings + """
            public sealed class TaskItem : AggregateRoot<int> { }
            """);
        ids.Should().Equal(ArchitectureRules.DomainEntitiesNotPublic);
    }

    [Fact]
    public async Task Dmarch003_PublicEntity_IsReported()
    {
        var ids = await AnalyzerHarness.RunAsync<DomainEntityVisibilityAnalyzer>(Module, Usings + """
            public sealed class Subtask : Entity<int> { }
            """);
        ids.Should().Equal(ArchitectureRules.DomainEntitiesNotPublic);
    }

    [Fact]
    public async Task Dmarch003_InternalAggregateAndEntity_AreClean()
    {
        var ids = await AnalyzerHarness.RunAsync<DomainEntityVisibilityAnalyzer>(Module, Usings + """
            internal sealed class TaskItem : AggregateRoot<int> { }
            internal sealed class Subtask : Entity<int> { }
            """);
        ids.Should().BeEmpty();
    }

    // ---- DMARCH004: API and contract types never expose a domain type ----

    private const string DomainTypes = """
        namespace DomusMind.Domain.Family
        {
            public class Member : DomusMind.Domain.Abstractions.Entity<int> { }
        }
        """;

    [Theory]
    [InlineData("DomusMind.Api")]
    [InlineData("DomusMind.Contracts")]
    public async Task Dmarch004_DomainTypeInMemberSignature_IsReported(string assembly)
    {
        var ids = await AnalyzerHarness.RunAsync<DomainTypeExposureAnalyzer>(assembly, DomainTypes + """
            namespace DomusMind.Api
            {
                public sealed class MemberModel
                {
                    public DomusMind.Domain.Family.Member Member { get; set; } = null!;
                }
            }
            """);
        ids.Should().Contain(ArchitectureRules.NoDomainTypeInApiSurface);
    }

    [Fact]
    public async Task Dmarch004_DomainTypeAsMethodReturn_IsReported()
    {
        var ids = await AnalyzerHarness.RunAsync<DomainTypeExposureAnalyzer>("DomusMind.Api", DomainTypes + """
            namespace DomusMind.Api
            {
                public sealed class MembersController : Microsoft.AspNetCore.Mvc.ControllerBase
                {
                    public DomusMind.Domain.Family.Member Get() => null!;
                }
            }
            """);
        ids.Should().Contain(ArchitectureRules.NoDomainTypeInApiSurface);
    }

    [Fact]
    public async Task Dmarch004_DomainTypeAsBaseType_IsReported()
    {
        var ids = await AnalyzerHarness.RunAsync<DomainTypeExposureAnalyzer>("DomusMind.Contracts", DomainTypes + """
            namespace DomusMind.Contracts
            {
                public class MemberModel : DomusMind.Domain.Family.Member { }
            }
            """);
        ids.Should().Contain(ArchitectureRules.NoDomainTypeInApiSurface);
    }

    [Fact]
    public async Task Dmarch004_DomainTypeInGenericArgument_IsReported()
    {
        var ids = await AnalyzerHarness.RunAsync<DomainTypeExposureAnalyzer>("DomusMind.Contracts", DomainTypes + """
            namespace DomusMind.Contracts
            {
                public sealed class MembersModel
                {
                    public System.Collections.Generic.List<DomusMind.Domain.Family.Member> Items { get; set; } = new();
                }
            }
            """);
        ids.Should().Contain(ArchitectureRules.NoDomainTypeInApiSurface);
    }

    [Fact]
    public async Task Dmarch004_ModelsWithoutDomainTypes_AreClean()
    {
        var ids = await AnalyzerHarness.RunAsync<DomainTypeExposureAnalyzer>("DomusMind.Contracts", DomainTypes + """
            namespace DomusMind.Contracts
            {
                public sealed class MemberModel { public string Name { get; set; } = ""; }
            }
            """);
        ids.Should().BeEmpty();
    }

    [Fact]
    public async Task Dmarch004_NonPublicMemberUsingDomainType_IsClean()
    {
        var ids = await AnalyzerHarness.RunAsync<DomainTypeExposureAnalyzer>("DomusMind.Api", DomainTypes + """
            namespace DomusMind.Api
            {
                public sealed class MembersController : Microsoft.AspNetCore.Mvc.ControllerBase
                {
                    private DomusMind.Domain.Family.Member Load() => null!;
                }
            }
            """);
        ids.Should().BeEmpty();
    }

    // ---- DMARCH005: no controllers in module assemblies ----

    [Fact]
    public async Task Dmarch005_ControllerInModule_IsReported()
    {
        var ids = await AnalyzerHarness.RunAsync<ModuleControllerAnalyzer>(Module, Usings + """
            public sealed class TasksController : ControllerBase { }
            """);
        ids.Should().Equal(ArchitectureRules.NoControllersInModules);
    }

    [Fact]
    public async Task Dmarch005_NoControllerInModule_IsClean()
    {
        var ids = await AnalyzerHarness.RunAsync<ModuleControllerAnalyzer>(Module, Usings + """
            internal sealed class CreateTask { }
            """);
        ids.Should().BeEmpty();
    }

    [Fact]
    public async Task Dmarch005_ControllerInApi_IsNotApplied()
    {
        var ids = await AnalyzerHarness.RunAsync<ModuleControllerAnalyzer>("DomusMind.Api", Usings + """
            public sealed class TasksController : ControllerBase { }
            """);
        ids.Should().BeEmpty();
    }

    // ---- DMARCH006: a use-case file holds exactly one handler ----

    private const string TwoHandlers = Usings + """
        internal sealed record AddCommand : ICommand<int>;
        internal sealed record GetQuery : IQuery<int>;
        internal sealed class AddHandler : ICommandHandler<AddCommand, int>
        { public Task<int> Handle(AddCommand command, CancellationToken ct) => Task.FromResult(1); }
        internal sealed class GetHandler : IQueryHandler<GetQuery, int>
        { public Task<int> Handle(GetQuery query, CancellationToken ct) => Task.FromResult(1); }
        """;

    [Fact]
    public async Task Dmarch006_TwoHandlersInOneFile_IsReported()
    {
        var ids = await AnalyzerHarness.RunAsync<OneHandlerPerFileAnalyzer>(Module, TwoHandlers);
        ids.Should().Contain(ArchitectureRules.OneHandlerPerFile);
    }

    [Fact]
    public async Task Dmarch006_OneHandlerPerFile_IsClean()
    {
        var ids = await AnalyzerHarness.RunAsync<OneHandlerPerFileAnalyzer>(Module,
        [
            ("Add.cs", Usings + """
                internal sealed record AddCommand : ICommand<int>;
                internal sealed class AddHandler : ICommandHandler<AddCommand, int>
                { public Task<int> Handle(AddCommand command, CancellationToken ct) => Task.FromResult(1); }
                """),
            ("Get.cs", Usings + """
                internal sealed record GetQuery : IQuery<int>;
                internal sealed class GetHandler : IQueryHandler<GetQuery, int>
                { public Task<int> Handle(GetQuery query, CancellationToken ct) => Task.FromResult(1); }
                """),
        ]);
        ids.Should().BeEmpty();
    }

    // ---- Stable IDs ----

    [Fact]
    public void RuleIds_AreStable()
    {
        ArchitectureRules.MessagesAndHandlersInternal.Should().Be("DMARCH001");
        ArchitectureRules.ModuleReferencesOnlyContracts.Should().Be("DMARCH002");
        ArchitectureRules.DomainEntitiesNotPublic.Should().Be("DMARCH003");
        ArchitectureRules.NoDomainTypeInApiSurface.Should().Be("DMARCH004");
        ArchitectureRules.NoControllersInModules.Should().Be("DMARCH005");
        ArchitectureRules.OneHandlerPerFile.Should().Be("DMARCH006");
    }
}

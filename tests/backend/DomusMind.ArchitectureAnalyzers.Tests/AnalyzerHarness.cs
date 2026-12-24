using System.Collections.Immutable;
using DomusMind.ArchitectureAnalyzers;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Diagnostics;

namespace DomusMind.ArchitectureAnalyzers.Tests;

/// <summary>Compiles in-memory sources and runs one analyzer over them.</summary>
internal static class AnalyzerHarness
{
    public const string Stubs = """
        namespace DomusMind.Application.Abstractions.Messaging
        {
            public interface ICommand<TResponse> { }
            public interface IQuery<TResponse> { }
            public interface ICommandHandler<TCommand, TResponse> where TCommand : ICommand<TResponse>
            { System.Threading.Tasks.Task<TResponse> Handle(TCommand command, System.Threading.CancellationToken ct); }
            public interface IQueryHandler<TQuery, TResponse> where TQuery : IQuery<TResponse>
            { System.Threading.Tasks.Task<TResponse> Handle(TQuery query, System.Threading.CancellationToken ct); }
        }
        namespace DomusMind.Domain.Abstractions
        {
            public abstract class Entity<TId> { }
            public abstract class AggregateRoot<TId> : Entity<TId> { }
        }
        namespace Microsoft.AspNetCore.Mvc
        {
            public abstract class ControllerBase { }
        }
        """;

    public static MetadataReference[] BaseReferences { get; } =
        ((string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!)
            .Split(Path.PathSeparator)
            .Where(p => Path.GetFileName(p) is "System.Runtime.dll" or "System.Private.CoreLib.dll" or "netstandard.dll" or "System.Collections.dll" or "System.Threading.Tasks.dll")
            .Select(p => (MetadataReference)MetadataReference.CreateFromFile(p))
            .ToArray();

    /// <summary>Builds a dependency assembly with the given name and returns a reference to it.</summary>
    public static MetadataReference BuildDependency(string assemblyName, string source)
    {
        var compilation = CSharpCompilation.Create(
            assemblyName,
            [CSharpSyntaxTree.ParseText(source)],
            BaseReferences,
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));
        var stream = new MemoryStream();
        var result = compilation.Emit(stream);
        Assert.True(result.Success, string.Join(Environment.NewLine, result.Diagnostics));
        return MetadataReference.CreateFromImage(stream.ToArray());
    }

    /// <summary>Runs analyzer <typeparamref name="TAnalyzer"/> and returns the diagnostic IDs it reports.</summary>
    public static async Task<string[]> RunAsync<TAnalyzer>(
        string assemblyName,
        IEnumerable<(string Path, string Text)> files,
        params MetadataReference[] extraReferences)
        where TAnalyzer : DiagnosticAnalyzer, new()
    {
        var trees = files
            .Append((Path: "Stubs.cs", Text: Stubs))
            .Select(f => CSharpSyntaxTree.ParseText(f.Text, path: f.Path))
            .ToArray();

        var compilation = CSharpCompilation.Create(
            assemblyName,
            trees,
            BaseReferences.Concat(extraReferences),
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));

        var compileErrors = compilation.GetDiagnostics()
            .Where(d => d.Severity == DiagnosticSeverity.Error)
            .Select(d => d.ToString())
            .ToArray();
        Assert.True(compileErrors.Length == 0, "The fixture does not compile: " + string.Join(Environment.NewLine, compileErrors));

        var diagnostics = await compilation
            .WithAnalyzers([new TAnalyzer()])
            .GetAnalyzerDiagnosticsAsync();

        return diagnostics.Select(d => d.Id).OrderBy(id => id).ToArray();
    }

    public static Task<string[]> RunAsync<TAnalyzer>(string assemblyName, string source, params MetadataReference[] extraReferences)
        where TAnalyzer : DiagnosticAnalyzer, new()
        => RunAsync<TAnalyzer>(assemblyName, [("Source.cs", source)], extraReferences);
}

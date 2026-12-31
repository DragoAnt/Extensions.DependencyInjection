using System.Collections.Immutable;
using System.Globalization;
using static Microsoft.CodeAnalysis.CSharp.CSharpSyntaxTree;

namespace DragoAnt.Extensions.DependencyInjection.Tests.Utils;

/// <summary>
/// Runs the generator and compiles its output together with the source, so a test can check that the result is valid C#.
/// </summary>
internal sealed class GeneratedCompilation
{
    // The generated code needs only these few members of Microsoft.Extensions.DependencyInjection.
    private const string DependencyInjectionStub =
        """
        using System;

        namespace Microsoft.Extensions.DependencyInjection;

        public enum ServiceLifetime { Singleton, Scoped, Transient }

        public class ServiceDescriptor
        {
            public ServiceDescriptor(Type serviceType, Type implementationType, ServiceLifetime lifetime) { }
            public ServiceDescriptor(Type serviceType, Func<IServiceProvider, object> factory, ServiceLifetime lifetime) { }
        }

        public interface IServiceCollection
        {
            void Add(ServiceDescriptor item);
        }

        public static class ServiceProviderServiceExtensions
        {
            public static T GetRequiredService<T>(this IServiceProvider provider) => throw null!;
            public static object GetRequiredService(this IServiceProvider provider, Type serviceType) => throw null!;
        }
        """;

    private readonly Compilation _compilation;

    private GeneratedCompilation(Compilation compilation, string code)
    {
        _compilation = compilation;
        Code = code;
    }

    public string Code { get; }

    public ImmutableArray<Diagnostic> Diagnostics => _compilation.GetDiagnostics();

    public ImmutableArray<Diagnostic> Errors => [..Diagnostics.Where(d => d.Severity == DiagnosticSeverity.Error)];

    public INamedTypeSymbol GetType(string fullName)
        => _compilation.GetTypeByMetadataName(fullName) ?? throw new InvalidOperationException($"Type '{fullName}' was not found in:\n{Code}");

    public static GeneratedCompilation Run(string source, string cultureName = "en-US")
    {
        var compilation = CSharpCompilation.Create(
            "TestAssembly",
            [
                ParseText("global using System;"), // as ImplicitUsings does
                ParseText(ReadEmbeddedCode("code.ResolveAttributes.cs")),
                ParseText(DependencyInjectionStub),
                ParseText(source),
            ],
            [
                MetadataReference.CreateFromFile(typeof(object).Assembly.Location),
                MetadataReference.CreateFromFile(typeof(IServiceProvider).Assembly.Location),
                MetadataReference.CreateFromFile(Path.Combine(Path.GetDirectoryName(typeof(object).Assembly.Location)!, "System.Runtime.dll")),
            ],
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));

        var originalCulture = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo(cultureName);

            CSharpGeneratorDriver.Create(new DependencyGenerator())
                .RunGeneratorsAndUpdateCompilation(compilation, out var updated, out _);

            return new GeneratedCompilation(updated, updated.SyntaxTrees.Last().ToString());
        }
        finally
        {
            CultureInfo.CurrentCulture = originalCulture;
        }
    }
}

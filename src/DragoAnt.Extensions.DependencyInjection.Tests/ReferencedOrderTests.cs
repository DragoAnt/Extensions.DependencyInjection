extern alias referenced;

using System.Globalization;
using FluentAssertions;
using referenced::DragoAnt.Extensions.DependencyInjection.Referenced;
using static Microsoft.CodeAnalysis.CSharp.CSharpSyntaxTree;

namespace DragoAnt.Extensions.DependencyInjection.Tests;

public class ReferencedOrderTests
{
    [Fact]
    public void ReferencedMethods_AreCalledInOrdinalOrder()
    {
        var originalCulture = CultureInfo.CurrentCulture;
        try
        {
            // The order of en-US puts "IdX" before "IPAddressX", the ordinal order puts it after.
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("en-US");

            var compilation = CSharpCompilation.Create(
                "TestAssembly",
                references: [CreateReferencedAssembly("IdX"), CreateReferencedAssembly("IPAddressX")]);

            var code = CSharpGeneratorDriver.Create(new ReferencedDependenciesGenerator())
                .RunGenerators(compilation).GetRunResult().GeneratedTrees.Single().ToString();

            code.Split('\n').Select(line => line.Trim()).Where(line => line.EndsWith("X.Add(services);", StringComparison.Ordinal))
                .Should().Equal("IPAddressX.Add(services);", "IdX.Add(services);");
        }
        finally
        {
            CultureInfo.CurrentCulture = originalCulture;
        }
    }

    private static MetadataReference CreateReferencedAssembly(string name)
        => CSharpCompilation.Create(
            name,
            [ParseText(ReadEmbeddedCode("code.ResolveAttributes.cs")), ParseText($"""[assembly:ResolveAssembly("{name}.Add")]""")],
            [MetadataReference.CreateFromFile(typeof(object).Assembly.Location)],
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary)).ToMetadataReference();
}

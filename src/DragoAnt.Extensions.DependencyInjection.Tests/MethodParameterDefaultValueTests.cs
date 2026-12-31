using System.Globalization;

namespace DragoAnt.Extensions.DependencyInjection.Tests;

public class MethodParameterDefaultValueTests : BaseDependencySourceGeneratorTests
{
    [Fact]
    public void FactoryInterface_FormatsDoubleDefaultValueWithInvariantCulture()
    {
        var originalCulture = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("de-DE");

            var generatedCode = RunFactoryGenerator("""
                namespace DragoAnt.Extensions.DependencyInjection.Tests;

                [ResolveFactory]
                public class Sample
                {
                    public Sample(double ratio = 10.01) { }
                }
                """);

            Assert.DoesNotContain("10,01", generatedCode);
            Assert.Contains("double ratio = 10.01", generatedCode);
        }
        finally
        {
            CultureInfo.CurrentCulture = originalCulture;
        }
    }
}

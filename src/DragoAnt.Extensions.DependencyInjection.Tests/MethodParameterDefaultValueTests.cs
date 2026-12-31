using System.Globalization;
using DragoAnt.Extensions.DependencyInjection.Tests.Utils;
using FluentAssertions;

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

    [Theory]
    [InlineData("bool", "true", "true")]
    [InlineData("byte", "7", "7")]
    [InlineData("int", "-5", "-5")]
    [InlineData("int?", "5", "5")]
    [InlineData("long", "long.MinValue", "-9223372036854775808")]
    [InlineData("ulong", "ulong.MaxValue", "18446744073709551615")]
    [InlineData("double", "10.01", "10.01")]
    [InlineData("double", "-1e300", "-1E+300")]
    [InlineData("double", "double.NaN", "double.NaN")]
    [InlineData("double", "double.PositiveInfinity", "double.PositiveInfinity")]
    [InlineData("double", "double.NegativeInfinity", "double.NegativeInfinity")]
    [InlineData("float", "1.5f", "1.5F")]
    [InlineData("float", "float.MaxValue", "3.4028235E+38F")]
    [InlineData("float", "float.NaN", "float.NaN")]
    [InlineData("float", "float.PositiveInfinity", "float.PositiveInfinity")]
    [InlineData("float", "float.NegativeInfinity", "float.NegativeInfinity")]
    [InlineData("float?", "1.5f", "1.5F")]
    [InlineData("decimal", "-1.5m", "-1.5M")]
    [InlineData("decimal", "decimal.MaxValue", "79228162514264337593543950335M")]
    [InlineData("char", "'a'", "'a'")]
    [InlineData("char", @"'\''", @"'\''")]
    [InlineData("char", @"'\n'", @"'\n'")]
    [InlineData("string", "\"text\"", "\"text\"")]
    [InlineData("string", "\"\"", "\"\"")]
    [InlineData("string", @"""a \""b\"" c""", @"""a \""b\"" c""")]
    [InlineData("string", @"""\""\""\""""", @"""\""\""\""""")]
    [InlineData("string", @"""a\r\nb""", @"""a\r\nb""")]
    [InlineData("string", @"""a\\b""", @"""a\\b""")]
    [InlineData("string?", "null", "default")]
    [InlineData("Guid", "default", "default")]
    [InlineData("Color", "Color.Red", "(Color)1")]
    [InlineData("Color", "Color.None", "(Color)0")]
    [InlineData("Color", "Color.Negative", "(Color)(-1)")]
    [InlineData("Color?", "Color.Red", "(Color)1")]
    [InlineData("Color?", "null", "default")]
    public void FactoryInterface_KeepsDefaultValue(string type, string defaultValue, string expected)
    {
        // Swedish has a decimal comma and U+2212 as the minus sign.
        var result = GeneratedCompilation.Run($$"""
            #nullable enable
            using System;

            namespace Sample;

            public enum Color { Negative = -1, None = 0, Red = 1 }

            [ResolveFactory]
            public class Model
            {
                public Model({{type}} value = {{defaultValue}}) { }
            }
            """, "sv-SE");

        result.Errors.Should().BeEmpty();
        result.Code.Should().Contain($"Create({type} value = {expected});");

        var source = result.GetType("Sample.Model").InstanceConstructors.Single().Parameters.Single();
        var generated = result.GetType("TestAssembly.IModelFactory").GetMembers("Create").OfType<IMethodSymbol>().Single().Parameters.Single();
        generated.ExplicitDefaultValue.Should().Be(source.ExplicitDefaultValue);
    }
}

using DragoAnt.Extensions.DependencyInjection.Tests.Utils;
using FluentAssertions;

namespace DragoAnt.Extensions.DependencyInjection.Tests;

public class FactoryConstructorTests
{
    [Theory]
    [InlineData("", true)]
    [InlineData("[Obsolete]", true)]
    [InlineData("[ResolveFactoryIgnoreCtor]", false)]
    [InlineData("[Obsolete, ResolveFactoryIgnoreCtor]", false)]
    public void Factory_SkipsOnlyConstructorsMarkedWithIgnoreAttribute(string attributes, bool inFactory)
    {
        var result = GeneratedCompilation.Run($$"""
            using System;

            namespace Sample;

            [ResolveFactory]
            public class Model
            {
                public Model(long always) { }

                {{attributes}}
                public Model(int tested) { }
            }
            """);

        string[] expected = inFactory ? ["always", "tested"] : ["always"];

        result.Errors.Should().BeEmpty();
        result.GetType("TestAssembly.IModelFactory").GetMembers("Create").OfType<IMethodSymbol>()
            .Select(m => m.Parameters.Single().Name)
            .Should().Equal(expected);
    }
}

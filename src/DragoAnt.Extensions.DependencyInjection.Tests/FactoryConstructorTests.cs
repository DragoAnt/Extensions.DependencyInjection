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
    [Theory]
    [InlineData("notnull", "notnull")]
    [InlineData("class", "class")]
    [InlineData("class?", "class?")]
    [InlineData("struct", "struct")]
    [InlineData("unmanaged", "unmanaged")]
    [InlineData("new()", "new()")]
    [InlineData("Base", "global::Sample.Base")]
    [InlineData("notnull, IDisposable, new()", "notnull, global::System.IDisposable, new()")]

    public void Factory_GeneratesValidConstraints(string constraint, string expected)
    {
        var result = GeneratedCompilation.Run($$"""
            using System;
            namespace Sample;
            public class Base { }
            [ResolveFactory]
            public class Model<T> where T : {{constraint}}
            {
                public Model(int number) { }
            }
            """);
        result.Errors.Should().BeEmpty();
        result.Code.Split('\n').Select(line => line.Trim())
            .Should().Contain($"where T : {expected}");
    }
}

using System.Text.RegularExpressions;
using DragoAnt.Extensions.DependencyInjection.Tests.Utils;
using FluentAssertions;

namespace DragoAnt.Extensions.DependencyInjection.Tests;

/// <summary>
/// The order of en-US puts "IdX" before "IPAddressX", the ordinal order puts it after.
/// </summary>
public class GeneratedOrderTests
{
    [Fact]
    public void Dependencies_AreRegisteredInOrdinalOrder()
    {
        var code = GeneratedCompilation.Run("""
            namespace Sample;

            [ResolveDependency]
            public class IdX { }

            [ResolveDependency]
            public class IPAddressX { }
            """).Code;

        Matches(code, @"services\.Add\(new\(typeof\((\w+)\)").Should().Equal("IPAddressX", "IdX");
    }

    [Fact]
    public void Factories_AreGeneratedInOrdinalOrder()
    {
        var code = GeneratedCompilation.Run("""
            namespace Sample;

            [ResolveFactory]
            public class IdX { }

            [ResolveFactory]
            public class IPAddressX { }
            """).Code;

        Matches(code, @"sealed class (\w+)").Should().Equal("IPAddressXFactory", "IdXFactory");
    }

    [Fact]
    public void Usings_AreGeneratedInOrdinalOrder()
    {
        var code = GeneratedCompilation.Run("""
            namespace IdX
            {
                [ResolveDependency]
                public class First { }
            }

            namespace IPAddressX
            {
                [ResolveDependency]
                public class Second { }
            }
            """).Code;

        Matches(code, @"(?m)^using (I\w+);").Should().Equal("IPAddressX", "IdX");
    }

    private static string[] Matches(string code, string pattern)
        => [..Regex.Matches(code, pattern).Select(m => m.Groups[1].Value)];
}

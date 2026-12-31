using System.Globalization;
using Microsoft.CodeAnalysis.CSharp;

namespace DragoAnt.Extensions.DependencyInjection;

internal readonly struct MethodParameterModel(IParameterSymbol parameter, bool forceExplicitParameter)
{
    public bool IsEmpty => Parameter == null;
    
    private IParameterSymbol Parameter { get; } = parameter;

    public string Name => Parameter.Name;

    public ITypeSymbol Type => Parameter.Type;
    
    private string TypeName => Type.ToDisplayString(SymbolDisplayFormat.MinimallyQualifiedFormat);

    /// <summary>
    /// Is factory method parameter or not
    /// </summary>
    public bool IsExplicitParameter { get; } = forceExplicitParameter || GetIsExplicitParameter(parameter);

    public void CollectUsings(ISet<string> namespaces) => Parameter.Type.CollectNamespaces(namespaces);

    public string ToSignature(bool forInterface)
    {
        if (Parameter.HasExplicitDefaultValue && forInterface)
        {
            return $"{TypeName} {Name} = {GetDefaultValueLiteral(Parameter)}";
        }

        return $"{TypeName} {Name}";
    }

    private static string GetDefaultValueLiteral(IParameterSymbol parameter)
    {
        var literal = parameter.ExplicitDefaultValue switch
        {
            null => "default",
            string v => SymbolDisplay.FormatLiteral(v, quote: true),
            char v => SymbolDisplay.FormatLiteral(v, quote: true),
            bool v => v ? "true" : "false",
            float.NaN => "float.NaN",
            float.PositiveInfinity => "float.PositiveInfinity",
            float.NegativeInfinity => "float.NegativeInfinity",
            // "R" keeps all digits when the compiler runs on .NET Framework (Visual Studio)
            float v => v.ToString("R", CultureInfo.InvariantCulture) + "F",
            double.NaN => "double.NaN",
            double.PositiveInfinity => "double.PositiveInfinity",
            double.NegativeInfinity => "double.NegativeInfinity",
            double v => v.ToString("R", CultureInfo.InvariantCulture),
            decimal v => v.ToString(CultureInfo.InvariantCulture) + "M",
            IFormattable v => v.ToString(null, CultureInfo.InvariantCulture),
            { } v => v.ToString(),
        };

        // The default value of an enum parameter is a number of its underlying type
        var type = parameter.Type is INamedTypeSymbol { OriginalDefinition.SpecialType: SpecialType.System_Nullable_T } nullable
            ? nullable.TypeArguments[0]
            : parameter.Type;
        if (type.TypeKind != TypeKind.Enum || parameter.ExplicitDefaultValue is null)
        {
            return literal;
        }

        var typeName = type.ToDisplayString(SymbolDisplayFormat.MinimallyQualifiedFormat);
        return literal[0] == '-' ? $"({typeName})({literal})" : $"({typeName}){literal}";
    }

    public string ToCall(string providerFieldName, MethodModel? executingMethod)
    {
        var parameter = this;
        var castToType = Parameter.Type;
        if (executingMethod is not null)
        {
            parameter = executingMethod.Value.GetEquivalentParameter(parameter, true) ?? parameter;
        }

        return $"{GetCast(parameter, castToType)}{GetCallParam(parameter, providerFieldName)}";
    }

    private static string GetCast(MethodParameterModel parameter, ITypeSymbol? castToType)
        => castToType is null ||HasSameType(parameter, castToType)
            ? string.Empty
            : $"({castToType.ToDisplayString(SymbolDisplayFormat.MinimallyQualifiedFormat)})";

    public static bool HasSameType(MethodParameterModel parameter, ITypeSymbol castToType) 
        => SymbolEqualityComparer.IncludeNullability.Equals(parameter.Type, castToType);

    private static string GetCallParam(MethodParameterModel parameter, string providerFieldName)
        => parameter.IsExplicitParameter ? parameter.Name : $"{providerFieldName}.GetRequiredService<{parameter.TypeName}>()";

    private static bool GetIsExplicitParameter(IParameterSymbol p)
    {
        var attributes = p.GetAttributes();
        // ReSharper disable SimplifyConditionalTernaryExpression
        return attributes.Any(attr => AttributeNames.ResolveFactoryParameter.IsMatchAttr(attr))
            ? true
            : attributes.Any(attr => AttributeNames.ResolveFactoryService.IsMatchAttr(attr))
                ? false
                : p.Type.IsImplicitParameter() && 
                  //NOTE: If we want resolve generating factory in constructor. For source generator it will be unknown type
                  !p.Type.ToDisplayString().EndsWith("Factory", StringComparison.Ordinal);
        // ReSharper restore SimplifyConditionalTernaryExpression
    }
}
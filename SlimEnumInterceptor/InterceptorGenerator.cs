using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace SlimEnumInterceptor;

[Generator]
public sealed partial class InterceptorGenerator : IIncrementalGenerator
{
    private static readonly EqualityComparer<INamedTypeSymbol> NamedSymbolEqualityComparer =
        EqualityComparer<INamedTypeSymbol>.Create(SymbolEqualityComparer.Default.Equals,
            SymbolEqualityComparer.Default.GetHashCode);

    public void Initialize(IncrementalGeneratorInitializationContext context)
    {
        // if (!System.Diagnostics.Debugger.IsAttached)
        // {
        //     System.Diagnostics.Debugger.Launch();
        // }
        Intercept_IsDefined(context);
        Intercept_GetValues(context);
        Intercept_GetValuesAsUnderlyingType(context);
        Intercept_GetNames(context);
        Intercept_GetName(context);
    }

    private static IEnumerable<IGrouping<INamedTypeSymbol, InterceptableLocation>> GroupTargetsByEnumType(
        ImmutableArray<InterceptorTarget> interceptorTargets)
    {
        return interceptorTargets.GroupBy(it => it.EnumType, it => it.InterceptableLocation,
            NamedSymbolEqualityComparer);
    }

    private static string GetFullyQualifiedName(INamedTypeSymbol namedType,
        NullableFlowState topLevelNullability = NullableFlowState.NotNull)
    {
        return namedType.ToDisplayString(topLevelNullability, SymbolDisplayFormat.FullyQualifiedFormat);
    }

    private static IEnumerable<IFieldSymbol> GetEnumValues(INamedTypeSymbol enumType)
    {
        var enumeration = enumType.GetMembers()
            .OfType<IFieldSymbol>()
            .Where(fs => fs.HasConstantValue)
            .Index();
        var orderedEnumeration = enumType.EnumUnderlyingType switch
        {
            // https://learn.microsoft.com/en-us/dotnet/api/system.enum.getvalues?view=net-10.0#system-enum-getvalues(system-type) remarks, that the values are returned ordered by the binary representation of the value (i.e. unsigned-representation for integers)
            {Name: nameof(SByte)} => enumeration.OrderBy(t => (byte) (sbyte) t.Item.ConstantValue!),
            {Name: nameof(Byte)} => enumeration.OrderBy(t => (byte) t.Item.ConstantValue!),
            {Name: nameof(Int16)} => enumeration.OrderBy(t => (ushort) (short) t.Item.ConstantValue!),
            {Name: nameof(UInt16)} => enumeration.OrderBy(t => (ushort) t.Item.ConstantValue!),
            {Name: nameof(Int32)} => enumeration.OrderBy(t => (uint) (int) t.Item.ConstantValue!),
            {Name: nameof(UInt32)} => enumeration.OrderBy(t => (uint) t.Item.ConstantValue!),
            {Name: nameof(Int64)} => enumeration.OrderBy(t => (ulong) (long) t.Item.ConstantValue!),
            {Name: nameof(UInt64)} => enumeration.OrderBy(t => (ulong) t.Item.ConstantValue!),
            // No other types supported in .NET 10, but...
            _ => enumeration.OrderBy(t => t.Item.ConstantValue),
        };
        return orderedEnumeration
            // https://learn.microsoft.com/en-us/dotnet/api/system.enum.getnames?view=net-10.0#system-enum-getnames(system-type) remarks, that "If there are enumerated constants with same value, the order of their corresponding names is unspecified."
            // We go for definition-order, as that is reproducible; it may be impossible to match the runtime behavior anyway
            .ThenBy(t => t.Index)
            .Select(t => t.Item);
    }

    private static IEnumerable<IFieldSymbol> GetUniqueEnumValues(INamedTypeSymbol enumType)
    {
        var enumValues = GetEnumValues(enumType);
        return enumType.EnumUnderlyingType switch
        {
            // https://learn.microsoft.com/en-us/dotnet/api/system.enum.getname?view=net-10.0#system-enum-getname(system-type-system-object) remarks, that it does not guarantee which name is returned fpr same underlying values.
            // We will always return the first defined
            {Name: nameof(SByte)} => enumValues.DistinctBy(fs => (sbyte) fs.ConstantValue!),
            {Name: nameof(Byte)} => enumValues.DistinctBy(fs => (byte) fs.ConstantValue!),
            {Name: nameof(Int16)} => enumValues.DistinctBy(fs => (short) fs.ConstantValue!),
            {Name: nameof(UInt16)} => enumValues.DistinctBy(fs => (ushort) fs.ConstantValue!),
            {Name: nameof(Int32)} => enumValues.DistinctBy(fs => (int) fs.ConstantValue!),
            {Name: nameof(UInt32)} => enumValues.DistinctBy(fs => (uint) fs.ConstantValue!),
            {Name: nameof(Int64)} => enumValues.DistinctBy(fs => (long) fs.ConstantValue!),
            {Name: nameof(UInt64)} => enumValues.DistinctBy(fs => (ulong) fs.ConstantValue!),
            // No other types supported in .NET 10, but...
            _ => enumValues.DistinctBy(fs => fs.ConstantValue),
        };
    }

    private record InterceptorTarget(InterceptableLocation InterceptableLocation, INamedTypeSymbol EnumType);
}
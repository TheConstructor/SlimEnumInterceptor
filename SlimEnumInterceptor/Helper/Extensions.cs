using System.Collections.Immutable;
using Microsoft.CodeAnalysis;

namespace SlimEnumInterceptor.Helper;

internal static class Extensions
{
    public static IncrementalValuesProvider<TSource> WhereIsNotNull<TSource>(
        this IncrementalValuesProvider<TSource?> source
    )
        where TSource : class
        => source.SelectMany(ImmutableArray<TSource> (item, _) => item != null ? [item] : []);
}
using System;
using System.Text;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Operations;
using SlimEnumInterceptor.Helper;

namespace SlimEnumInterceptor;

public sealed partial class InterceptorGenerator
{
    private static void Intercept_GetName(IncrementalGeneratorInitializationContext context)
    {
        var getNameInvocations = context.SyntaxProvider
            .CreateSyntaxProvider(
                static (syntaxNode, ct) => syntaxNode is InvocationExpressionSyntax
                {
                    Expression: MemberAccessExpressionSyntax
                    {
                        Name.Identifier.ValueText: nameof(Enum.GetName),
                    },
                    ArgumentList.Arguments.Count: 1
                },
                static (syntaxContext, ct) =>
                {
                    if (syntaxContext.Node is InvocationExpressionSyntax invocation
                        && syntaxContext.SemanticModel.GetOperation(syntaxContext.Node, ct) is IInvocationOperation
                        {
                            TargetMethod:
                            {
                                Name : nameof(Enum.GetName),
                                ContainingType:
                                {
                                    Name: nameof(Enum),
                                    ContainingNamespace:
                                    {
                                        Name: "System",
                                        ContainingNamespace.IsGlobalNamespace: true,
                                    }
                                },
                                TypeArguments: [INamedTypeSymbol {TypeKind: TypeKind.Enum} targetEnum]
                            },
                        }
                        && syntaxContext.SemanticModel.GetInterceptableLocation(invocation, ct) is { } location)
                    {
                        return new InterceptorTarget(location, targetEnum);
                    }

                    return null;
                }
            )
            .WhereIsNotNull()
            .Collect();

        context.RegisterSourceOutput(
            getNameInvocations,
            (sourceProductionContext, interceptorTargets) =>
            {
                var sb = new StringBuilder();
                sb.Append( // lang=cs
                    """
                    #nullable enable
                    namespace System.Runtime.CompilerServices
                    {
                        [global::System.Diagnostics.Conditional("DEBUG")]
                        [global::System.AttributeUsage(global::System.AttributeTargets.Method, AllowMultiple = true)]
                        sealed file class InterceptsLocationAttribute : global::System.Attribute
                        {
                            public InterceptsLocationAttribute(int version, string data)
                            {
                                _ = version;
                                _ = data;
                            }
                        }
                    }

                    namespace SlimEnumInterceptor.Interceptors
                    {
                        static file class EnumInterceptors
                        {
                    """);
                foreach (var groupedTargets in GroupTargetsByEnumType(interceptorTargets))
                {
                    foreach (var location in groupedTargets)
                    {
                        sb.Append( // lang=cs
                            $"""

                                     {location.GetInterceptsLocationAttributeSyntax()} // {location.GetDisplayLocation()}
                             """);
                    }

                    var enumType = groupedTargets.Key;
                    var enumTypeName = GetFullyQualifiedName(enumType);
                    sb.Append( // lang=cs
                        $"""

                                 [global::System.Runtime.CompilerServices.MethodImpl(global::System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
                                 public static string? GetName({enumTypeName} value)
                         """);
                    using var members = GetUniqueEnumValues(enumType)
                        .GetEnumerator();
                    if (members.MoveNext())
                    {
                        sb.Append($$"""

                                                => value switch
                                                {
                                                    {{enumTypeName}}.{{members.Current.Name}} => nameof({{enumTypeName}}.{{members.Current.Name}}),
                                    """);
                        while (members.MoveNext())
                        {
                            sb.Append($"""
                                       
                                                       {enumTypeName}.{members.Current.Name} => nameof({enumTypeName}.{members.Current.Name}),
                                       """);
                        }

                        sb.Append("""

                                                  _ => null,
                                              };
                                  """);
                    }
                    else
                    {
                        sb.Append("""

                                              => null; 
                                  """);
                    }
                }

                sb.Append( // lang=cs
                    """

                        }
                    }
                    """);

                sourceProductionContext.AddSource("SlimEnumInterceptor.GetName.g.cs", sb.ToString());
            });
    }
}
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
    private static void Intercept_GetValues(IncrementalGeneratorInitializationContext context)
    {
        var getValuesInvocations = context.SyntaxProvider
            .CreateSyntaxProvider(
                static (syntaxNode, ct) => syntaxNode is InvocationExpressionSyntax
                {
                    Expression: MemberAccessExpressionSyntax
                    {
                        Name.Identifier.ValueText: nameof(Enum.GetValues),
                    },
                    ArgumentList.Arguments.Count: 0
                },
                static (syntaxContext, ct) =>
                {
                    if (syntaxContext.Node is InvocationExpressionSyntax invocation
                        && syntaxContext.SemanticModel.GetOperation(syntaxContext.Node, ct) is IInvocationOperation
                        {
                            TargetMethod:
                            {
                                Name : nameof(Enum.GetValues),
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
            getValuesInvocations,
            (sourceProductionContext, interceptorTargets) =>
            {
                var sb = new StringBuilder();
                sb.Append( // lang=cs
                    $$"""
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
                var i = 0;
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
                                 public static {enumTypeName}[] GetValues{i++}()
                         """);
                    using var members = GetEnumValues(enumType)
                        .GetEnumerator();
                    if (members.MoveNext())
                    {
                        sb.Append($"""

                                               => [{enumTypeName}.{members.Current.Name}
                                   """);
                        while (members.MoveNext())
                        {
                            sb.Append($"""
                                       ,
                                                   {enumTypeName}.{members.Current.Name}
                                       """);
                        }

                        sb.Append("];");
                    }
                    else
                    {
                        sb.Append($"""

                                               => []; 
                                   """);
                    }
                }

                sb.Append( // lang=cs
                    """

                        }
                    }
                    """);

                sourceProductionContext.AddSource("SlimEnumInterceptor.GetValues.g.cs", sb.ToString());
            });
    }
}
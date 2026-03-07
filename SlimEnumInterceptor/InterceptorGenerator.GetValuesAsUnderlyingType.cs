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
    private static void Intercept_GetValuesAsUnderlyingType(IncrementalGeneratorInitializationContext context)
    {
        var getValuesAsUnderlyingTypeInvocations = context.SyntaxProvider
            .CreateSyntaxProvider(
                static (syntaxNode, ct) => syntaxNode is InvocationExpressionSyntax
                {
                    Expression: MemberAccessExpressionSyntax
                    {
                        Name.Identifier.ValueText: nameof(Enum.GetValuesAsUnderlyingType),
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
                                Name : nameof(Enum.GetValuesAsUnderlyingType),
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
            getValuesAsUnderlyingTypeInvocations,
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
                    var underlyingTypeName = GetFullyQualifiedName(enumType.EnumUnderlyingType!);
                    sb.Append( // lang=cs
                        $"""

                                 [global::System.Runtime.CompilerServices.MethodImpl(global::System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
                                 public static global::System.Array GetValuesAsUnderlyingType{i++}()
                         """);
                    using var members = GetEnumValues(enumType)
                        .GetEnumerator();
                    if (members.MoveNext())
                    {
                        sb.Append($$"""

                                                => new {{underlyingTypeName}}[] {
                                                    ({{underlyingTypeName}}){{enumTypeName}}.{{members.Current.Name}}
                                    """);
                        while (members.MoveNext())
                        {
                            sb.Append($"""
                                       ,
                                                       ({underlyingTypeName}){enumTypeName}.{members.Current.Name}
                                       """);
                        }

                        sb.Append("""
                                  
                                              };
                                  """);
                    }
                    else
                    {
                        sb.Append($"""

                                               => new {underlyingTypeName}[0]; 
                                   """);
                    }
                }

                sb.Append( // lang=cs
                    """

                        }
                    }
                    """);

                sourceProductionContext.AddSource("SlimEnumInterceptor.GetValuesAsUnderlyingType.g.cs", sb.ToString());
            });
    }
}
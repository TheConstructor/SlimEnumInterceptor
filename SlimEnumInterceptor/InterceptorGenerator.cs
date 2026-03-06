using System;
using System.Diagnostics;
using System.Linq;
using System.Text;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Operations;
using SlimEnumInterceptor.Helper;

namespace SlimEnumInterceptor;

[Generator]
public class InterceptorGenerator : IIncrementalGenerator
{
    public void Initialize(IncrementalGeneratorInitializationContext context)
    {
        // if (!Debugger.IsAttached)
        // {
        //     Debugger.Launch();
        // }
        var isDefinedInvocations = context.SyntaxProvider
            .CreateSyntaxProvider(
                static (syntaxNode, ct) => syntaxNode is InvocationExpressionSyntax
                {
                    Expression: MemberAccessExpressionSyntax
                    {
                        Name.Identifier.ValueText: nameof(Enum.IsDefined),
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
                                Name : nameof(Enum.IsDefined),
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
            isDefinedInvocations,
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
                foreach (var groupedTargets in interceptorTargets.GroupBy(it => it.EnumType,
                             it => it.InterceptableLocation, SymbolEqualityComparer.Default))
                {
                    foreach (var location in groupedTargets)
                    {
                        sb.Append( // lang=cs
                            $"""

                                     {location.GetInterceptsLocationAttributeSyntax()} // {location.GetDisplayLocation()}
                             """);
                    }

                    var enumType = (INamedTypeSymbol) groupedTargets.Key!;
                    var enumTypeName = enumType.ToDisplayString(
                        NullableFlowState.NotNull,
                        SymbolDisplayFormat.FullyQualifiedFormat);
                    sb.Append( // lang=cs
                        $"""

                                 [global::System.Runtime.CompilerServices.MethodImpl(global::System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
                                 public static bool IsDefined({enumTypeName} value)
                         """);
                    using var members = enumType.GetMembers()
                        .OfType<IFieldSymbol>()
                        .Where(fs => fs.HasConstantValue)
                        .GetEnumerator();
                    if (members.MoveNext())
                    {
                        sb.Append($"""

                                               => value is {enumTypeName}.{members.Current.Name}
                                   """);
                        while (members.MoveNext())
                        {
                            sb.Append($"""

                                                   or {enumTypeName}.{members.Current.Name}
                                       """);
                        }

                        sb.Append(';');
                    }
                    else
                    {
                        sb.Append($"""

                                               => false; 
                                   """);
                    }
                }

                sb.Append( // lang=cs
                    """

                        }
                    }
                    """);

                sourceProductionContext.AddSource("SlimEnumInterceptor.IsDefined.g.cs", sb.ToString());
            });
    }

    private record InterceptorTarget(InterceptableLocation InterceptableLocation, INamedTypeSymbol EnumType);
}
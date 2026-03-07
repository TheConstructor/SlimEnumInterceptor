using System;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using Xunit;

namespace SlimEnumInterceptor.Tests;

[SuppressMessage("Usage", "CA2263", Justification = "We don't want it replaced by the interceptor")]
public class EnumWithAliasTests
{
    [Theory]
    [InlineData(EnumWithAlias.Unknown)]
    [InlineData(EnumWithAlias.Off)]
    [InlineData(EnumWithAlias.On)]
    [InlineData((EnumWithAlias) (-2))]
    public void IsDefined(EnumWithAlias value)
    {
        Assert.Equal(Enum.IsDefined(typeof(EnumWithAlias), value), Enum.IsDefined(value));
    }

    [Theory]
    [InlineData(EnumWithAlias.Unknown)]
    [InlineData(EnumWithAlias.Off)]
    [InlineData(EnumWithAlias.On)]
    [InlineData((EnumWithAlias) (-2))]
    public void GetName(EnumWithAlias value)
    {
        Assert.Equal(Enum.GetName(typeof(EnumWithAlias), value), Enum.GetName(value));
    }

    [Fact]
    public void EnumWithAlias_GetValues()
    {
        Assert.Equal(Enum.GetValues(typeof(EnumWithAlias)).Cast<EnumWithAlias>(), Enum.GetValues<EnumWithAlias>());
    }

    [Fact]
    public void EnumWithAlias_GetValuesAsUnderlyingType()
    {
        Assert.Equal(
            (int[]) Enum.GetValuesAsUnderlyingType(typeof(EnumWithAlias)),
            Assert.IsType<int[]>(Enum.GetValuesAsUnderlyingType<EnumWithAlias>()));
    }

    [Fact]
    public void EnumWithAlias_GetNames()
    {
        Assert.Equal(Enum.GetNames(typeof(EnumWithAlias)), Enum.GetNames<EnumWithAlias>());
    }
}
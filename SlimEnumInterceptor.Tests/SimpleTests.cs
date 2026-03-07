using System;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using Xunit;

namespace SlimEnumInterceptor.Tests;

[SuppressMessage("Usage", "CA2263", Justification = "We don't want it replaced by the interceptor")]
public class SimpleTests
{
    [Theory]
    [InlineData(SimpleEnum.One)]
    [InlineData(SimpleEnum.Two)]
    [InlineData(SimpleEnum.Three)]
    [InlineData((SimpleEnum)(-1))]
    public void IsDefined(SimpleEnum value)
    {
        Assert.Equal(Enum.IsDefined(typeof(SimpleEnum), value), Enum.IsDefined(value));
    }

    [Theory]
    [InlineData(SimpleEnum.One)]
    [InlineData(SimpleEnum.Two)]
    [InlineData(SimpleEnum.Three)]
    [InlineData((SimpleEnum)(-1))]
    public void GetName(SimpleEnum value)
    {
        Assert.Equal(Enum.GetName(typeof(SimpleEnum), value), Enum.GetName(value));
    }

    [Fact]
    public void SimpleEnum_GetValues()
    {
        Assert.Equal(Enum.GetValues(typeof(SimpleEnum)).Cast<SimpleEnum>(), Enum.GetValues<SimpleEnum>());
    }

    [Fact]
    public void SimpleEnum_GetValuesAsUnderlyingType()
    {
        Assert.Equal(
            (int[]) Enum.GetValuesAsUnderlyingType(typeof(SimpleEnum)),
            Assert.IsType<int[]>(Enum.GetValuesAsUnderlyingType<SimpleEnum>()));
    }

    [Fact]
    public void SimpleEnum_GetNames()
    {
        Assert.Equal(Enum.GetNames(typeof(SimpleEnum)), Enum.GetNames<SimpleEnum>());
    }
}
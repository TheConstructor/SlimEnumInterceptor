using System;
using Xunit;

namespace SlimEnumInterceptor.Tests;

public class SimpleTests
{
    public static TheoryData<SimpleEnum, bool> IsDefined_Data =
    [
        (SimpleEnum.One, true),
        (SimpleEnum.Two, true),
        (SimpleEnum.Three, true),
        ((SimpleEnum) (-1), false),
    ];

    [Theory]
    [MemberData(nameof(IsDefined_Data))]
    public void IsDefined(SimpleEnum value, bool expectedResult)
    {
        Assert.Equal(expectedResult, Enum.IsDefined(value));
    }
}
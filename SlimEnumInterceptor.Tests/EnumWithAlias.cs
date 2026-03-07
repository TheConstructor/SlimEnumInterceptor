using System.Numerics;

namespace SlimEnumInterceptor.Tests;

public enum EnumWithAlias
{
    Unknown = -1,
    Off,
    On,
    False = Off,
    True = On,
}
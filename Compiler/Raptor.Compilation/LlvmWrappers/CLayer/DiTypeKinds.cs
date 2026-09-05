namespace Raptor.Compilation.LlvmWrappers.CLayer;

public static class DiTypeKinds
{
    public const uint Invalid = 0;
    public const uint Address = 1;
    public const uint Boolean = 2;
    public const uint ComplexFloat = 3;
    public const uint Float = 4;
    public const uint Signed = 5;
    public const uint SignedChar = 6;
    public const uint Unsigned = 7;
    public const uint UnsignedChar = 8;
    public const uint ImaginaryFloat = 9;
    public const uint PackedDecimal = 10;
    public const uint NumericString = 11;
    public const uint Edited = 12;
    public const uint SignedFixed = 13;
    public const uint UnsignedFixed = 14;
    public const uint DecimalFloat = 15;
    public const uint UTF = 16;
    public const uint LoUser = 128;
    public const uint HiUser = 25;
}

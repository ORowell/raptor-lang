namespace Raptor.Compilation.Modules;

public enum TypeKind
{
    Void = 0,
    I8 = 1,
    I16 = 2,
    I32 = 3,
    I64 = 4,
    F32 = 5,
    F64 = 6,
    Function = 7,
    Pointer = 8,
    Struct = 9,
    Enum = 10,
    Array = 11,
    Slice = 12,
}

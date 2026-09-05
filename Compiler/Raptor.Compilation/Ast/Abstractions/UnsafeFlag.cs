namespace Raptor.Compilation.Ast.Abstractions;

[Flags]
public enum UnsafeFlag
{
    None = 0,
    CallUnsafe = 1,
    PointerCast = 2,
    StructInternals = 4,
    Default = 8,
}

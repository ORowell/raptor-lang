using Raptor.Compilation.LlvmWrappers.CLayer;

namespace Raptor.Compilation.LlvmWrappers;

public class Primitives
{
    public TypeRef Void { get; } = TypeRef.Primitive("void", TypeVariety.Void);

    public TypeRef Bool { get; } = TypeRef.Primitive("bool", TypeVariety.Bool);

    public TypeRef I8 { get; } = TypeRef.Primitive("i8", TypeVariety.I8);

    public TypeRef I16 { get; } = TypeRef.Primitive("i16", TypeVariety.I16);

    public TypeRef I32 { get; } = TypeRef.Primitive("i32", TypeVariety.I32);

    public TypeRef I64 { get; } = TypeRef.Primitive("i64", TypeVariety.I64);

    public TypeRef F32 { get; } = TypeRef.Primitive("f32", TypeVariety.F32);

    public TypeRef F64 { get; } = TypeRef.Primitive("f64", TypeVariety.F64);

    public TypeRef Unknown { get; } = TypeRef.Primitive("unknown", TypeVariety.Void);

    public LlvmTypeRef? SliceType { get; set; } = null;

    public Dictionary<int, TypeRef> FuncTypes { get; } = new();

    public Dictionary<LlvmTypeRef, LlvmMetadataRef?> DiTypes { get; } = new();
}

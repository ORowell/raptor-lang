using Raptor.Compilation.LlvmWrappers.CLayer;

namespace Raptor.Compilation.LlvmWrappers;

// Reference type so that the _llvm field in TypeRef is connected for things like Mutable, which have different
// TypeRef objects but the same underlying LLVM type.
public class LlvmTypeRefWrapper
{
    public LlvmTypeRef? Llvm { get; set; }
}

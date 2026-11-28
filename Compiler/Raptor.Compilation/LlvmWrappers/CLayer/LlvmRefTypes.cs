using Raptor.Compilation.Utility;

namespace Raptor.Compilation.LlvmWrappers.CLayer;

public struct LlvmBasicBlockRef
{
    public nint Ref { get; set; }

    public LlvmValueRef Parent => Llvm.GetBasicBlockParent(this);
}

public struct LlvmBuilderRef
{
    public nint Ref { get; set; }
}

public struct LlvmContextRef
{
    public nint Ref { get; set; }
}

public struct LlvmDataLayoutRef
{
    public nint Ref { get; set; }
}

public struct LlvmDiBuilderRef
{
    public nint Ref { get; set; }
}

public struct LlvmMetadataRef
{
    public nint Ref { get; set; }
}

public struct LlvmModuleRef
{
    public nint Ref { get; set; }
}

public struct LlvmBitcodePartsRef
{
    public nint Ref { get; set; }
}

public struct LlvmTargetMachineRef
{
    public nint Ref { get; set; }
}

public struct LlvmTargetRef
{
    public nint Ref { get; set; }
}

public struct LlvmTypeRef : IEquatable<LlvmTypeRef>
{
    public nint Ref { get; set; }

    public LlvmTypeId Kind => Llvm.GetTypeId(this);

    public override bool Equals(object? obj) => obj is LlvmTypeRef other && Equals(other);

    public bool Equals(LlvmTypeRef other) => Ref == other.Ref;

    public static bool operator ==(LlvmTypeRef left, LlvmTypeRef right)
    {
        return left.Equals(right);
    }

    public static bool operator !=(LlvmTypeRef left, LlvmTypeRef right)
    {
        return !(left == right);
    }

    public override int GetHashCode()
    {
        return Ref.GetHashCode();
    }
}

public struct LlvmValueRef
{
    public nint Ref { get; set; }

    public unsafe LlvmBasicBlockRef AppendBasicBlock(string name)
    {
        return Llvm.CreateBasicBlock(name.ToSbytes(), this);
    }
}

public struct LlvmExecutionEngineRef
{
    public nint Ref { get; set; }
}

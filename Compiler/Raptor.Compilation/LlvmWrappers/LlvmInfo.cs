using Raptor.Compilation.LlvmWrappers.CLayer;

namespace Raptor.Compilation.LlvmWrappers;

public struct LlvmInfo
{
    public LlvmInfo(LlvmContextRef context, LlvmModuleRef module, LlvmTargetMachineRef targetMachine, Primitives primitives)
    {
        Context = context;
        Module = module;
        TargetMachine = targetMachine;
        Primitives = primitives;
    }

    public LlvmContextRef Context { get; }

    public LlvmModuleRef Module { get; }

    public LlvmTargetMachineRef TargetMachine { get; }

    public Primitives Primitives { get; }
}

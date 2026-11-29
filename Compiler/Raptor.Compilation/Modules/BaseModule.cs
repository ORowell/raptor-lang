using Raptor.Compilation.Ast;
using Raptor.Compilation.BuildLogging;
using Raptor.Compilation.LlvmWrappers;

namespace Raptor.Compilation.Modules;

// All the functions registered in here are registered as from libraries. This stops them being exported from every library and causing duplicate issues
public class BaseModule : Module
{
    public const string SliceLengthFuncName = "raptor.slice.length";
    public const string SliceFromPtrFuncName = "raptor.slice.fromptr";

    private const string StackSaveFuncName = "llvm.stacksave.p0";
    private const string StackRestoreFuncName = "llvm.stackrestore.p0";

    public BaseModule()
        : base(ModuleName.Empty)
    { }

    public Struct GetString() => _structs["string"];

    public Struct GetAllocator() => _structs["Allocator"];

    public Struct GetContext() => _structs["Context"];

    public TypeRef MutContextType() => GetContext().Type.Mutable();

    public TypeRef MutContextPtr() => MutContextType().PointerType();

    public Struct GetReflectionStruct() => _structs["Type"];

    public Struct GetAccessModifierEnum() => _structs["AccessModifier"];

    public Struct GetTypeKindEnum() => _structs["TypeKind"];

    public Struct GetTypeKindVariantType(TypeKind typeKind) => _structs[Struct.GetVariantTypeName("TypeKind", typeKind.ToString())];

    public Struct GetStructField() => _structs["StructField"];

    public Struct GetEnumVariant() => _structs["EnumVariant"];

    public Struct GetApplicationVersion() => _structs["ApplicationVersion"];

    public void RegisterIntrinsics(BuildState buildState, ModuleRegistry moduleRegistry, string packageName)
    {
        RegisterFunction(
            StackSaveFuncName,
            moduleRegistry.Primitives.I8.PointerType(),
            new FunctionArgument[0],
            ExternSource.C,
            buildState,
            AccessModifier.Public,
            false,
            true,
            false,
            false,
            packageName,
            moduleRegistry);

        RegisterFunction(
            StackRestoreFuncName,
            moduleRegistry.Primitives.Void,
            [new FunctionArgument("ptr", moduleRegistry.Primitives.I8.PointerType(), (IExpr?)null)],
            ExternSource.C,
            buildState,
            AccessModifier.Public,
            false,
            true,
            false,
            false,
            packageName,
            moduleRegistry);
    }

    public Function GetStackSave(ModuleRegistry moduleRegistry)
    {
        return GetInternalFunction(StackSaveFuncName, new TypeRef[0], moduleRegistry).ExtractFunction();
    }

    public Function GetStackRestore(ModuleRegistry moduleRegistry)
    {
        return GetInternalFunction(StackRestoreFuncName, [moduleRegistry.Primitives.I8.PointerType()], moduleRegistry).ExtractFunction();
    }

    public void RegisterSliceFunctions(BuildState buildState, ModuleRegistry moduleRegistry, string packageName)
    {
        FunctionArgument[] lenArgs =
        [
            new("context", MutContextPtr(), (IExpr?)null),
            new("slice", moduleRegistry.Primitives.I8.SliceType().PointerType(), (IExpr?)null),
        ];

        RegisterFunction(
            SliceLengthFuncName,
            moduleRegistry.Primitives.I32,
            lenArgs,
            ExternSource.None,
            buildState,
            AccessModifier.Public,
            false,
            true,
            false,
            false,
            packageName,
            moduleRegistry);

        FunctionArgument[] fromPtrArgs =
        [
            new("context", MutContextPtr(), (IExpr?)null),
            new("ptr", moduleRegistry.Primitives.I8.PointerType(), (IExpr?)null),
            new("length", moduleRegistry.Primitives.I32, (IExpr?)null),
        ];

        RegisterFunction(
            SliceFromPtrFuncName,
            moduleRegistry.Primitives.I8.SliceType(),
            fromPtrArgs,
            ExternSource.None,
            buildState,
            AccessModifier.Public,
            true,
            true,
            false,
            false,
            packageName,
            moduleRegistry);
    }

    public void CodeGenSliceFunctions(IrBuilder builder, LlvmInfo llvmInfo, ModuleRegistry moduleRegistry)
    {
        CodeGenSliceLength(builder, llvmInfo, moduleRegistry);
        CodeGenSliceFromPtr(builder, llvmInfo, moduleRegistry);
    }

    private void CodeGenSliceLength(IrBuilder builder, LlvmInfo llvmInfo, ModuleRegistry moduleRegistry)
    {
        Function func = GetInternalFunction(SliceLengthFuncName, [moduleRegistry.Primitives.I8.PointerType()], moduleRegistry).ExtractFunction();
        ValueRef function = func.ToLlvm(llvmInfo);
        builder.PositionBuilderAtEnd(function.AppendBasicBlock("entry"));

        ValueRef[] args = function.GetParams(func.Args.Select(x => x.Type).ToArray());
        ValueRef thisPtr = args[1];
        ValueRef length = thisPtr.StructGep(builder, 1, moduleRegistry.Primitives.I32).Load(builder);
        length.Return(builder);
    }

    private void CodeGenSliceFromPtr(IrBuilder builder, LlvmInfo llvmInfo, ModuleRegistry moduleRegistry)
    {
        Function func = GetInternalFunction(SliceFromPtrFuncName, [moduleRegistry.Primitives.I8.PointerType()], moduleRegistry).ExtractFunction();
        ValueRef function = func.ToLlvm(llvmInfo);
        builder.PositionBuilderAtEnd(function.AppendBasicBlock("entry"));

        ValueRef[] args = function.GetParams(func.Args.Select(x => x.Type).ToArray());
        ValueRef ptr = args[1];
        ValueRef length = args[2];

        ValueRef alloca = moduleRegistry.Primitives.I8.SliceType().Alloca(builder, "result");

        ValueRef dataGepSlice = alloca.StructGep(builder, 0, moduleRegistry.Primitives.I8.PointerType());
        dataGepSlice.Store(builder, ptr);

        ValueRef lengthGep = alloca.StructGep(builder, 1, moduleRegistry.Primitives.I32);
        lengthGep.Store(builder, length);

        alloca.Load(builder).Return(builder);
    }
}

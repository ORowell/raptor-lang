using Raptor.Compilation.Ast;
using Raptor.Compilation.Ast.Abstractions;
using Raptor.Compilation.BuildLogging;
using Raptor.Compilation.LlvmWrappers;
using Raptor.Compilation.LlvmWrappers.CLayer;
using Raptor.Compilation.Meta;
using Raptor.Compilation.Modules;
using Raptor.Compilation.Variables;

namespace Raptor.Compilation.CodeGen;

public interface ICodeGen
{
    ValueRef CodeGen(CodeGenContext context);

    ValueRef? GetAddress(CodeGenContext context);

    // TODO: this should probably just be the module context and primitives
    TypeRef Type(AnalysisContext context);

    VariableInfo? GetVarInfo(AnalysisContext context);

    CompTimeValue? AsCompTimeValue(AnalysisContext analysisContext);

    bool Returns(Primitives primitives);

    bool Branches(Primitives primitives);

    bool IsAddressable();

    unsafe TypedExpression* AsTypedExpression(AnalysisContext context, MetaAllocator allocator, LlvmInfo llvmInfo);
}

public readonly record struct CodeGenContext(
    IrBuilder Builder,
    ModuleContext ModuleContext,
    LlvmInfo LlvmInfo,
    Scope Scope,
    GenericLookup GenericLookup,
    string? Function,
    TypeRef? ReturnType,
    StringRepo StringRepo,
    ReflectionRepo Reflection)
{
    public ModuleRegistry ModuleRegistry => ModuleContext.ModuleRegistry;

    public Primitives Primitives => ModuleRegistry.Primitives;

    public LlvmMetadataRef? DebugScope => Scope.DebugScope;

    public CodeGenContext CloneForNewScope(BuildState buildState)
    {
        return new CodeGenContext(
            Builder,
            ModuleContext,
            LlvmInfo,
            Scope.CloneForNewScope(this, buildState),
            GenericLookup,
            Function,
            ReturnType,
            StringRepo,
            Reflection);
    }

    public CodeGenContext CloneForDefer(Scope scope)
    {
        return new CodeGenContext(
            Builder,
            ModuleContext,
            LlvmInfo,
            scope,
            GenericLookup,
            Function,
            ReturnType,
            StringRepo,
            Reflection);
    }

    public CodeGenContext CloneForFunction(
        string name,
        TypeRef returnType,
        LlvmMetadataRef? debugScope)
    {
        return new CodeGenContext(
            Builder,
            ModuleContext,
            LlvmInfo,
            Scope.CloneForFunction(debugScope),
            GenericLookup,
            name,
            returnType,
            StringRepo,
            Reflection);
    }

    public CodeGenContext CloneForLoop(ILoop loop, BuildState buildState)
    {
        return new CodeGenContext(
            Builder,
            ModuleContext,
            LlvmInfo,
            Scope.CloneForLoop(this, buildState, loop),
            GenericLookup,
            Function,
            ReturnType,
            StringRepo,
            Reflection);
    }
}

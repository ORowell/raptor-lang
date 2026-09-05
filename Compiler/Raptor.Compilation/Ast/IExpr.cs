using Raptor.Compilation.Ast.Abstractions;
using Raptor.Compilation.BuildLogging;
using Raptor.Compilation.CodeGen;
using Raptor.Compilation.LlvmWrappers;
using Raptor.Compilation.Modules;
using Raptor.Compilation.Parsing;
using Raptor.Compilation.Variables;

namespace Raptor.Compilation.Ast;

// Children of this must be immutable as generics may run over the same instance multiple times with different contexts.
public interface IExpr
{
    ICodeGen Analyse(AnalysisContext context, bool forStore);
}

public readonly record struct AnalysisContext(
    ModuleContext ModuleContext,
    VariableInfos VarInfos,
    UnsafeFlag UnsafeFlag,
    GenericLookup GenericLookup,
    TypeRef? ReturnType,
    ILoop? Loop,
    bool UnsafeExtern,
    ReflectionRepo Reflection)
{
    public ModuleRegistry ModuleRegistry => ModuleContext.ModuleRegistry;

    public Primitives Primitives => ModuleRegistry.Primitives;

    public AnalysisContext WithVarInfos(VariableInfos newVarInfos) =>
        new(ModuleContext, newVarInfos, UnsafeFlag, GenericLookup, ReturnType, Loop, UnsafeExtern, Reflection);

    public AnalysisContext WithUnsafe(UnsafeFlag unsafeFlag) =>
        new(ModuleContext, VarInfos, UnsafeFlag | unsafeFlag, GenericLookup, ReturnType, Loop, UnsafeExtern, Reflection);

    public bool ValidateLevel(ExprLevel expected, BuildState buildState)
    {
        if (expected == ExprLevel.TopLevel && ReturnType != null)
        {
            buildState.Add(LogRepo.ExprAtWrongLevel, "Can not define this inside a function.");
            return false;
        }

        if (expected == ExprLevel.InsideFunction && ReturnType == null)
        {
            buildState.Add(LogRepo.ExprAtWrongLevel, "This must be defined inside a function.");
            return false;
        }

        return true;
    }
}

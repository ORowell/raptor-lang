using Raptor.Compilation.Ast;
using Raptor.Compilation.Ast.Abstractions;
using Raptor.Compilation.LlvmWrappers;
using Raptor.Compilation.Variables;

namespace Raptor.Compilation.CodeGen;

public class DeferCodeGen : ICodeGen
{
    private readonly ICodeGen _toRun;

    public DeferCodeGen(ICodeGen toRun)
    {
        _toRun = toRun;
    }

    public ValueRef CodeGen(CodeGenContext context)
    {
        context.Scope.AddDefer(_toRun);
        return ValueRef.ConstBool(false, context.LlvmInfo);
    }

    public ValueRef? GetAddress(CodeGenContext context) => null;

    public TypeRef Type(AnalysisContext context) => context.Primitives.Void;

    public VariableInfo? GetVarInfo(AnalysisContext context) => null;

    public CompTimeValue? AsCompTimeValue(AnalysisContext analysisContext) => null;

    public bool Returns(Primitives primitives) => _toRun.Returns(primitives);

    public bool Branches(Primitives primitives) => _toRun.Branches(primitives);

    public bool IsAddressable() => false;
}

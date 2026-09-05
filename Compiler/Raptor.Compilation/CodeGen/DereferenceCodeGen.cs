using Raptor.Compilation.Ast;
using Raptor.Compilation.Ast.Abstractions;
using Raptor.Compilation.BuildLogging;
using Raptor.Compilation.LlvmWrappers;
using Raptor.Compilation.Variables;

namespace Raptor.Compilation.CodeGen;

public class DereferenceCodeGen : ICodeGen
{
    private readonly ICodeGen _expr;
    private readonly BuildState _buildState;

    public DereferenceCodeGen(ICodeGen expr, BuildState buildState)
    {
        _expr = expr;
        _buildState = buildState;
    }

    public ValueRef CodeGen(CodeGenContext context)
    {
        context.Builder.EmitLocation(_buildState.Location, context.DebugScope);

        var val = _expr.CodeGen(context);
        return val.Load(context.Builder);
    }

    public ValueRef? GetAddress(CodeGenContext context)
    {
        return _expr.CodeGen(context);
    }

    public TypeRef Type(AnalysisContext context)
    {
        return _expr.Type(context).DereferenceType() ?? context.Primitives.Unknown;
    }

    public VariableInfo? GetVarInfo(AnalysisContext context) => null;

    public CompTimeValue? AsCompTimeValue(AnalysisContext analysisContext) => null;

    public bool Returns(Primitives primitives) => false;

    public bool Branches(Primitives primitives) => false;

    public bool IsAddressable() => true;
}

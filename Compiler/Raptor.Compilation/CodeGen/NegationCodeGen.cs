using Raptor.Compilation.Ast;
using Raptor.Compilation.Ast.Abstractions;
using Raptor.Compilation.LlvmWrappers;
using Raptor.Compilation.Variables;

namespace Raptor.Compilation.CodeGen;

public class NegationCodeGen : ICodeGen
{
    private readonly ICodeGen _expr;

    public NegationCodeGen(ICodeGen expr)
    {
        _expr = expr;
    }

    public ValueRef CodeGen(CodeGenContext context)
    {
        ValueRef val = _expr.CodeGen(context);

        return val.Negate(context.Builder);
    }

    public ValueRef? GetAddress(CodeGenContext context) => null;

    public TypeRef Type(AnalysisContext context)
    {
        return _expr.Type(context);
    }

    public VariableInfo? GetVarInfo(AnalysisContext context) => null;

    // TODO: should probably support this
    public CompTimeValue? AsCompTimeValue(AnalysisContext analysisContext) => null;

    public bool Returns(Primitives primitives) => false;

    public bool Branches(Primitives primitives) => false;

    public bool IsAddressable() => false;
}

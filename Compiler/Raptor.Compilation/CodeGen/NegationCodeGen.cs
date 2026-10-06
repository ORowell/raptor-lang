using Raptor.Compilation.Ast;
using Raptor.Compilation.Ast.Abstractions;
using Raptor.Compilation.BuildLogging;
using Raptor.Compilation.LlvmWrappers;
using Raptor.Compilation.Meta;
using Raptor.Compilation.Variables;

namespace Raptor.Compilation.CodeGen;

public class NegationCodeGen : ICodeGen
{
    private readonly ICodeGen _expr;
    private readonly BuildState _buildState;

    public NegationCodeGen(ICodeGen expr, BuildState buildState)
    {
        _expr = expr;
        _buildState = buildState;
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

    public unsafe TypedExpression* AsTypedExpression(AnalysisContext context, MetaAllocator allocator, LlvmInfo llvmInfo)
    {
        var expr = new TypedNegationExpr
        {
            Expr = _expr.AsTypedExpression(context, allocator, llvmInfo),
        };

        return TypedExpression.Create(
            context,
            allocator,
            llvmInfo,
            Type(context),
            _buildState,
            expr,
            TypedExpr.TypedExprKind.Negation);
    }
}

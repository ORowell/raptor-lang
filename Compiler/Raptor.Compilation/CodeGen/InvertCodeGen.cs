using Raptor.Compilation.Ast;
using Raptor.Compilation.Ast.Abstractions;
using Raptor.Compilation.BuildLogging;
using Raptor.Compilation.LlvmWrappers;
using Raptor.Compilation.Meta;
using Raptor.Compilation.Variables;

namespace Raptor.Compilation.CodeGen;

public class InvertCodeGen : ICodeGen
{
    private readonly ICodeGen _toInvert;
    private readonly BuildState _buildState;

    public InvertCodeGen(ICodeGen toInvert, BuildState buildState)
    {
        _toInvert = toInvert;
        _buildState = buildState;
    }

    public ValueRef CodeGen(CodeGenContext context)
    {
        ValueRef val = _toInvert.CodeGen(context);
        return val.Xor(context.Builder, ValueRef.ConstBool(true, context.LlvmInfo));
    }

    public ValueRef? GetAddress(CodeGenContext context) => null;

    public TypeRef Type(AnalysisContext context) => context.Primitives.Bool;

    public VariableInfo? GetVarInfo(AnalysisContext context) => null;

    public CompTimeValue? AsCompTimeValue(AnalysisContext analysisContext)
    {
        CompTimeValue? compTime = _toInvert.AsCompTimeValue(analysisContext);
        if(compTime == null)
        {
            return null;
        }

        return new CompTimeValue(!compTime.AsValueType<bool>(), analysisContext.Primitives.Bool, analysisContext.ModuleContext);
    }

    public bool Returns(Primitives primitives) => false;

    public bool Branches(Primitives primitives) => false;

    public bool IsAddressable() => false;

    public unsafe TypedExpression* AsTypedExpression(AnalysisContext context, MetaAllocator allocator, LlvmInfo llvmInfo)
    {
        var expr = new TypedInvertExpr
        {
            Expr = _toInvert.AsTypedExpression(context, allocator, llvmInfo)
        };

        return TypedExpression.Create(
            context,
            allocator,
            llvmInfo,
            Type(context),
            _buildState,
            expr,
            TypedExpr.TypedExprKind.Invert);
    }
}

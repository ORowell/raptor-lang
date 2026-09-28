using Raptor.Compilation.Ast;
using Raptor.Compilation.Ast.Abstractions;
using Raptor.Compilation.BuildLogging;
using Raptor.Compilation.LlvmWrappers;
using Raptor.Compilation.Meta;
using Raptor.Compilation.Variables;

namespace Raptor.Compilation.CodeGen;

public class ContinueCodeGen : ICodeGen
{
    private readonly BuildState _buildState;

    public ContinueCodeGen(BuildState buildState)
    {
        _buildState = buildState;
    }

    public ValueRef CodeGen(CodeGenContext context)
    {
        if (context.Scope.Loop == null)
        {
            throw new CompilerException("Null loop was passed through to ContinueExpr.");
        }

        context.Builder.EmitLocation(_buildState.Location, context.DebugScope);

        context.Scope.RunDefersForLoop(context);
        context.Scope.Loop.Continue(context);

        return ValueRef.ConstBool(false, context.LlvmInfo);
    }

    public ValueRef? GetAddress(CodeGenContext context) => null;

    public TypeRef Type(AnalysisContext context) => context.Primitives.Void;

    public VariableInfo? GetVarInfo(AnalysisContext context) => null;

    public CompTimeValue? AsCompTimeValue(AnalysisContext analysisContext) => null;

    public bool Returns(Primitives primitives) => false;

    public bool Branches(Primitives primitives) => true;

    public bool IsAddressable() => false;

    public unsafe TypedExpression* AsTypedExpression(AnalysisContext context, MetaAllocator allocator, LlvmInfo llvmInfo)
    {
        var expr = new TypedContinueExpr();

        return TypedExpression.Create(
            context,
            allocator,
            llvmInfo,
            Type(context),
            _buildState,
            expr,
            TypedExpr.TypedExprKind.Continue);
    }
}

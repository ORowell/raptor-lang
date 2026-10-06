using Raptor.Compilation.Ast;
using Raptor.Compilation.Ast.Abstractions;
using Raptor.Compilation.BuildLogging;
using Raptor.Compilation.LlvmWrappers;
using Raptor.Compilation.Meta;
using Raptor.Compilation.Variables;

namespace Raptor.Compilation.CodeGen;

public class ReturnCodeGen : ICodeGen
{
    private readonly ICodeGen? _toReturn;
    private readonly BuildState _buildState;

    public ReturnCodeGen(ICodeGen? toReturn, BuildState buildState)
    {
        _toReturn = toReturn;
        _buildState = buildState;
    }

    public ValueRef CodeGen(CodeGenContext context)
    {
        context.Builder.EmitLocation(_buildState.Location, context.DebugScope);

        context.Scope.RunDefersForFunction(context);

        if (_toReturn == null)
        {
            context.Builder.CreateRetVoid();
        }
        else
        {
            _toReturn.CodeGen(context).Return(context.Builder);
        }

        return ValueRef.ConstBool(false, context.LlvmInfo);
    }

    public ValueRef? GetAddress(CodeGenContext context) => null;

    public TypeRef Type(AnalysisContext context) => context.Primitives.Void;

    public VariableInfo? GetVarInfo(AnalysisContext context) => null;

    public CompTimeValue? AsCompTimeValue(AnalysisContext analysisContext) => null;

    public bool Returns(Primitives primitives) => true;

    public bool Branches(Primitives primitives) => true;

    public bool IsAddressable() => false;

    public unsafe TypedExpression* AsTypedExpression(AnalysisContext context, MetaAllocator allocator, LlvmInfo llvmInfo)
    {
        var expr = new TypedReturnExpr
        {
            Value = _toReturn != null
                ? new RaptorMaybe<IntPtr>(RaptorMaybeKind.Some, (IntPtr)_toReturn.AsTypedExpression(context, allocator, llvmInfo))
                : new RaptorMaybe<IntPtr>(RaptorMaybeKind.None, 0),
        };

        return TypedExpression.Create(
            context,
            allocator,
            llvmInfo,
            Type(context),
            _buildState,
            expr,
            TypedExpr.TypedExprKind.Return);
    }
}

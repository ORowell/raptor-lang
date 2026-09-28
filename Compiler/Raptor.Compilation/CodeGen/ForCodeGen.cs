using Raptor.Compilation.Ast;
using Raptor.Compilation.Ast.Abstractions;
using Raptor.Compilation.BuildLogging;
using Raptor.Compilation.LlvmWrappers;
using Raptor.Compilation.LlvmWrappers.CLayer;
using Raptor.Compilation.Meta;
using Raptor.Compilation.Modules;
using Raptor.Compilation.Utility;
using Raptor.Compilation.Variables;

namespace Raptor.Compilation.CodeGen;

public class ForCodeGen : ICodeGen, ILoop
{
    private readonly ICodeGen _variableExpr;
    private readonly ICodeGen _start;
    private readonly ICodeGen _end;
    private readonly ICodeGen[] _body;

    private readonly BuildState _buildState;

    private LlvmBasicBlockRef _bodyBlock;
    private LlvmBasicBlockRef _continueBlock;
    private LlvmBasicBlockRef _increment;
    private LlvmBasicBlockRef _decrement;

    private ValueRef? _endHigherThanStart;

    public ForCodeGen(
        ICodeGen variableExpr,
        ICodeGen start,
        ICodeGen end,
        ICodeGen[] body,
        BuildState buildState)
    {
        _variableExpr = variableExpr;
        _start = start;
        _end = end;
        _body = body;
        _buildState = buildState;
    }

    public ValueRef CodeGen(CodeGenContext context)
    {
        context.Builder.EmitLocation(_buildState.Location, context.DebugScope);

        Function stackSave = context.ModuleRegistry.GetStackSave();
        Function stackRestore = context.ModuleRegistry.GetStackRestore();

        ValueRef savedOverall = stackSave.Call(context.Builder, new ValueRef[0]);

        CodeGenContext rangeContext = context.CloneForNewScope(_buildState);

        ValueRef startV = _start.CodeGen(rangeContext);
        ValueRef endV = _end.CodeGen(rangeContext);
        _endHigherThanStart = endV.GreaterThan(context.Builder, startV);

        ValueRef varPtr = _variableExpr.GetAddress(rangeContext)
            ?? throw new CompilerException("Address was not set for variable in 'for' loop.");

        varPtr.Store(context.Builder, startV);

        ValueRef savedIteration = stackSave.Call(context.Builder, new ValueRef[0]);

        LlvmValueRef parentBlock = context.Builder.GetInsertBlock().Parent;
        _bodyBlock = parentBlock.AppendBasicBlock("body");
        _continueBlock = parentBlock.AppendBasicBlock("continue");
        _increment = parentBlock.AppendBasicBlock("increment");
        _decrement = parentBlock.AppendBasicBlock("decrement");

        ValueRef areNotEqual = startV.NotEquals(context.Builder, endV);
        areNotEqual.CondBranch(context.Builder, _bodyBlock, _continueBlock);
        LlvmBasicBlockRef compare = parentBlock.AppendBasicBlock("compare");

        context.Builder.PositionBuilderAtEnd(_increment);
        ValueRef newValueIncrement = varPtr.Load(context.Builder).Add(context.Builder, ValueRef.ConstI32(1, context.LlvmInfo));
        varPtr.Store(context.Builder, newValueIncrement);
        context.Builder.CreateBranch(compare);

        context.Builder.PositionBuilderAtEnd(_decrement);
        ValueRef newValueDecrement = varPtr.Load(context.Builder).Subtract(context.Builder, ValueRef.ConstI32(1, context.LlvmInfo));
        varPtr.Store(context.Builder, newValueDecrement);
        context.Builder.CreateBranch(compare);

        context.Builder.PositionBuilderAtEnd(compare);

        ValueRef shouldContinue = varPtr.Load(context.Builder).NotEquals(context.Builder, endV);
        shouldContinue.CondBranch(context.Builder, _bodyBlock, _continueBlock);

        context.Builder.PositionBuilderAtEnd(_bodyBlock);
        stackRestore.Call(context.Builder, new[] { savedIteration });

        bool branches = _body.Any(x => x.Branches(context.Primitives));

        BlockUtility.CodeGen(
            rangeContext.CloneForLoop(this, _buildState),
            _body,
            true,
            branches);

        if (!branches)
        {
            _endHigherThanStart.CondBranch(context.Builder, _increment, _decrement);
        }

        context.Builder.PositionBuilderAtEnd(_continueBlock);
        stackRestore.Call(context.Builder, new[] { savedOverall });

        return ValueRef.ConstBool(false, context.LlvmInfo);
    }

    public void Continue(CodeGenContext context)
    {
        if (_endHigherThanStart == null)
        {
            throw new CompilerException("Could not determine whether the end was higher than the start for 'for' loop.");
        }

        _endHigherThanStart.CondBranch(context.Builder, _increment, _decrement);
    }

    public void Break(CodeGenContext context)
    {
        context.Builder.CreateBranch(_continueBlock);
    }

    public ValueRef? GetAddress(CodeGenContext context) => null;

    public TypeRef Type(AnalysisContext context) => context.Primitives.Void;

    public VariableInfo? GetVarInfo(AnalysisContext context) => null;

    public CompTimeValue? AsCompTimeValue(AnalysisContext analysisContext) => null;

    // May never enter the loop
    public bool Returns(Primitives primitives) => false;

    // May never enter the loop
    public bool Branches(Primitives primitives) => false;

    public bool IsAddressable() => false;

    public unsafe TypedExpression* AsTypedExpression(AnalysisContext context, MetaAllocator allocator, LlvmInfo llvmInfo)
    {
        var expr = new TypedForExpr
        {
            Variable = _variableExpr.AsTypedExpression(context, allocator, llvmInfo),
            Start = _start.AsTypedExpression(context, allocator, llvmInfo),
            End = _end.AsTypedExpression(context, allocator, llvmInfo),
            Body = _body.ToAnalysisSlice(allocator, context, llvmInfo),
        };

        return TypedExpression.Create(
            context,
            allocator,
            llvmInfo,
            Type(context),
            _buildState,
            expr,
            TypedExpr.TypedExprKind.For);
    }
}

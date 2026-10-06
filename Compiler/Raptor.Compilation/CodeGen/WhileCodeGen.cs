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

public class WhileCodeGen : ICodeGen, ILoop
{
    private readonly ICodeGen _cond;
    private readonly ICodeGen[] _body;

    private readonly BuildState _buildState;

    private LlvmBasicBlockRef _condBlock;
    private LlvmBasicBlockRef _bodyBlock;
    private LlvmBasicBlockRef _continueBlock;

    public WhileCodeGen(
        ICodeGen cond,
        ICodeGen[] body,
        BuildState buildState)
    {
        _cond = cond;
        _body = body;
        _buildState = buildState;
    }

    public ValueRef CodeGen(CodeGenContext context)
    {
        context.Builder.EmitLocation(_buildState.Location, context.DebugScope);

        Function stackSave = context.ModuleRegistry.GetStackSave();
        Function stackRestore = context.ModuleRegistry.GetStackRestore();

        ValueRef savedOverall = stackSave.Call(context.Builder, new ValueRef[0]);

        LlvmValueRef parentBlock = context.Builder.GetInsertBlock().Parent;
        _condBlock = parentBlock.AppendBasicBlock("whilecond");
        _bodyBlock = parentBlock.AppendBasicBlock("whilebody");
        _continueBlock = parentBlock.AppendBasicBlock("whilecontinue");

        context.Builder.CreateBranch(_condBlock);

        context.Builder.PositionBuilderAtEnd(_condBlock);
        ValueRef cond = _cond.CodeGen(context);
        ValueRef savedIteration = stackSave.Call(context.Builder, new ValueRef[0]);
        cond.CondBranch(context.Builder, _bodyBlock, _continueBlock);

        context.Builder.PositionBuilderAtEnd(_bodyBlock);
        stackRestore.Call(context.Builder, new[] { savedIteration });

        bool branches = _body.Any(x => x.Branches(context.Primitives));
        BlockUtility.CodeGen(
            context.CloneForLoop(this, _buildState),
            _body,
            true,
            branches);

        if (!branches)
        {
            context.Builder.CreateBranch(_condBlock);
        }

        context.Builder.PositionBuilderAtEnd(_continueBlock);
        stackRestore.Call(context.Builder, new[] { savedOverall });

        return ValueRef.ConstBool(false, context.LlvmInfo);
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

    public void Continue(CodeGenContext context)
    {
        context.Builder.CreateBranch(_condBlock);
    }

    public void Break(CodeGenContext context)
    {
        context.Builder.CreateBranch(_continueBlock);
    }

    public unsafe TypedExpression* AsTypedExpression(AnalysisContext context, MetaAllocator allocator, LlvmInfo llvmInfo)
    {
        var expr = new TypedWhileExpr
        {
            Cond = _cond.AsTypedExpression(context, allocator, llvmInfo),
            Body = _body.ToAnalysisSlice(allocator, context, llvmInfo),
        };

        return TypedExpression.Create(
            context,
            allocator,
            llvmInfo,
            Type(context),
            _buildState,
            expr,
            TypedExpr.TypedExprKind.While);
    }
}

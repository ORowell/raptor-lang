using Raptor.Compilation.Ast;
using Raptor.Compilation.Ast.Abstractions;
using Raptor.Compilation.BuildLogging;
using Raptor.Compilation.LlvmWrappers;
using Raptor.Compilation.LlvmWrappers.CLayer;
using Raptor.Compilation.Meta;
using Raptor.Compilation.Modules;
using Raptor.Compilation.Variables;

namespace Raptor.Compilation.CodeGen;

public class IfCodeGen : ICodeGen
{
    private readonly ICodeGen _cond;
    private readonly ICodeGen _ifBody;
    private readonly ICodeGen? _elseBody;

    private readonly BuildState _buildState;
    private readonly BuildState _endBuildState;

    public IfCodeGen(
        ICodeGen cond,
        ICodeGen ifBody,
        ICodeGen? elseBody,
        BuildState buildState,
        BuildState endBuildState)
    {
        _cond = cond;
        _ifBody = ifBody;
        _elseBody = elseBody;
        _buildState = buildState;
        _endBuildState = endBuildState;
    }

    public ValueRef CodeGen(CodeGenContext context)
    {
        context.Builder.EmitLocation(_buildState.Location, context.DebugScope);

        Function stackSave = context.ModuleRegistry.GetStackSave();
        Function stackRestore = context.ModuleRegistry.GetStackRestore();

        ValueRef saved = stackSave.Call(context.Builder, new ValueRef[0]);

        var condContext = context.CloneForNewScope(_buildState);

        ValueRef cond = _cond.CodeGen(condContext);

        bool returns = Returns(context.Primitives);

        LlvmValueRef parentBlock = context.Builder.GetInsertBlock().Parent;
        LlvmBasicBlockRef ifBlock = parentBlock.AppendBasicBlock("if");
        LlvmBasicBlockRef elseBlock = parentBlock.AppendBasicBlock("else");
        LlvmBasicBlockRef continueBlock = !returns ? parentBlock.AppendBasicBlock("continue") : ifBlock;

        cond.CondBranch(context.Builder, ifBlock, elseBlock);

        context.Builder.PositionBuilderAtEnd(ifBlock);
        _ifBody.CodeGen(condContext);
        if (!_ifBody.Branches(context.Primitives))
        {
            stackRestore.Call(context.Builder, new[] { saved });
            context.Builder.CreateBranch(continueBlock);
        }

        context.Builder.PositionBuilderAtEnd(elseBlock);
        if (_elseBody != null)
        {
            _elseBody.CodeGen(condContext);
        }
        else
        {
            context.Builder.EmitLocation(_buildState.Location, context.DebugScope);
        }

        if (_elseBody == null || !_elseBody.Branches(context.Primitives))
        {
            stackRestore.Call(context.Builder, new[] { saved });
            context.Builder.CreateBranch(continueBlock);
        }

        context.Builder.PositionBuilderAtEnd(continueBlock);
        if(!returns)
        {
            context.Builder.EmitLocation(_endBuildState.Location, context.DebugScope);
        }

        return ValueRef.ConstBool(false, context.LlvmInfo);
    }

    public ValueRef? GetAddress(CodeGenContext context) => null;

    public TypeRef Type(AnalysisContext context) => context.Primitives.Void;

    public VariableInfo? GetVarInfo(AnalysisContext context) => null;

    public CompTimeValue? AsCompTimeValue(AnalysisContext analysisContext) => null;

    public bool Returns(Primitives primitives) => _elseBody != null && _ifBody.Returns(primitives) && _elseBody.Returns(primitives);

    public bool Branches(Primitives primitives) => _elseBody != null && _ifBody.Branches(primitives) && _elseBody.Branches(primitives);

    public bool IsAddressable() => false;

    public unsafe TypedExpression* AsTypedExpression(AnalysisContext context, MetaAllocator allocator, LlvmInfo llvmInfo)
    {
        var expr = new TypedIfExpr
        {
            Condition = _cond.AsTypedExpression(context, allocator, llvmInfo),
            ThenBody = _ifBody.AsTypedExpression(context, allocator, llvmInfo),
            ElseBody = _elseBody != null
                ? new RaptorMaybe<IntPtr>(RaptorMaybeKind.Some, (IntPtr)_elseBody.AsTypedExpression(context, allocator, llvmInfo))
                : new RaptorMaybe<IntPtr>(RaptorMaybeKind.None, 0)
        };

        return TypedExpression.Create(
            context,
            allocator,
            llvmInfo,
            Type(context),
            _buildState,
            expr,
            TypedExpr.TypedExprKind.If);
    }
}

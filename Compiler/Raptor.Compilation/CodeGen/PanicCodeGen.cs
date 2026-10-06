using Raptor.Compilation.Ast;
using Raptor.Compilation.Ast.Abstractions;
using Raptor.Compilation.BuildLogging;
using Raptor.Compilation.LlvmWrappers;
using Raptor.Compilation.Meta;
using Raptor.Compilation.Variables;

namespace Raptor.Compilation.CodeGen;

public class PanicCodeGen : ICodeGen
{
    private readonly ICodeGen _message;
    private readonly BuildState _buildState;

    public PanicCodeGen(ICodeGen message, BuildState buildState)
    {
        _message = message;
        _buildState = buildState;
    }

    public ValueRef CodeGen(CodeGenContext context)
    {
        context.Builder.EmitLocation(_buildState.Location, context.DebugScope);

        ValueRef runtimeContext = Internals.ContextValueRef(context, _buildState);
        ValueRef message = _message.CodeGen(context);

        Internals.CallPanicReturnPoison(
            context.Builder,
            context.LlvmInfo,
            runtimeContext,
            message,
            context.ReturnType ?? throw new CompilerException("Return type missing for PanicExpr"),
            context.ModuleRegistry);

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
        var expr = new TypedPanicExpr
        {
            Message = _message.AsTypedExpression(context, allocator, llvmInfo),
        };

        return TypedExpression.Create(
            context,
            allocator,
            llvmInfo,
            Type(context),
            _buildState,
            expr,
            TypedExpr.TypedExprKind.Panic);
    }
}

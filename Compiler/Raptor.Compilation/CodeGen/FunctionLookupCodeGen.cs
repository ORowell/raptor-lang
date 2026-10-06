using Raptor.Compilation.Ast;
using Raptor.Compilation.Ast.Abstractions;
using Raptor.Compilation.BuildLogging;
using Raptor.Compilation.LlvmWrappers;
using Raptor.Compilation.Meta;
using Raptor.Compilation.Modules;
using Raptor.Compilation.Variables;

namespace Raptor.Compilation.CodeGen;

internal class FunctionLookupCodeGen : ICodeGen
{
    private readonly Function _func;
    private readonly BuildState _buildState;

    public FunctionLookupCodeGen(Function func, BuildState buildState)
    {
        _func = func;
        _buildState = buildState;
    }

    public ValueRef CodeGen(CodeGenContext context)
    {
        return _func.ToLlvm(context.LlvmInfo);
    }

    public ValueRef? GetAddress(CodeGenContext context) => null;

    public TypeRef Type(AnalysisContext context)
    {
        return _func.Type.PointerType();
    }
    public VariableInfo? GetVarInfo(AnalysisContext context) => null;

    public CompTimeValue? AsCompTimeValue(AnalysisContext analysisContext) => null;

    public bool Returns(Primitives primitives) => false;

    public bool Branches(Primitives primitives) => false;

    public bool IsAddressable() => false;

    public unsafe TypedExpression* AsTypedExpression(AnalysisContext context, MetaAllocator allocator, LlvmInfo llvmInfo)
    {
        var expr = new TypedFunctionLookupExpr
        {
            Function = context.Reflection.GetAnalysisFunction(_func, context.ModuleContext, allocator, llvmInfo, _buildState),
        };

        return TypedExpression.Create(
            context,
            allocator,
            llvmInfo,
            Type(context),
            _buildState,
            expr,
            TypedExpr.TypedExprKind.FunctionLookup);
    }
}

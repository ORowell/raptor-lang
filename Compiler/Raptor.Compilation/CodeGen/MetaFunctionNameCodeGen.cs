using Raptor.Compilation.Ast;
using Raptor.Compilation.Ast.Abstractions;
using Raptor.Compilation.BuildLogging;
using Raptor.Compilation.LlvmWrappers;
using Raptor.Compilation.Meta;
using Raptor.Compilation.Variables;

namespace Raptor.Compilation.CodeGen;

public class MetaFunctionNameCodeGen : ICodeGen
{
    private readonly BuildState _buildState;

    public MetaFunctionNameCodeGen(BuildState buildState)
    {
        _buildState = buildState;
    }

    public ValueRef CodeGen(CodeGenContext context)
    {
        string name = context.Function ?? throw new CompilerException("Called #function outside a function");

        return context.StringRepo.Get(context.Builder, name);
    }

    public ValueRef? GetAddress(CodeGenContext context) => null;

    public TypeRef Type(AnalysisContext context) => context.ModuleContext.StringType();

    public VariableInfo? GetVarInfo(AnalysisContext context) => null;

    public CompTimeValue? AsCompTimeValue(AnalysisContext analysisContext) => null;

    public bool Returns(Primitives primitives) => false;

    public bool Branches(Primitives primitives) => false;

    public bool IsAddressable() => false;

    public unsafe TypedExpression* AsTypedExpression(AnalysisContext context, MetaAllocator allocator, LlvmInfo llvmInfo)
    {
        var expr = new TypedMetaFunctionNameExpr();

        return TypedExpression.Create(
            context,
            allocator,
            llvmInfo,
            Type(context),
            _buildState,
            expr,
            TypedExpr.TypedExprKind.MetaFunctionName);
    }
}

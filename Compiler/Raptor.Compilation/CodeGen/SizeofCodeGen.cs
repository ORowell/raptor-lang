using Raptor.Compilation.Ast;
using Raptor.Compilation.Ast.Abstractions;
using Raptor.Compilation.BuildLogging;
using Raptor.Compilation.LlvmWrappers;
using Raptor.Compilation.Meta;
using Raptor.Compilation.Variables;

namespace Raptor.Compilation.CodeGen;

public class SizeOfCodeGen : ICodeGen
{
    private readonly TypeRef _type;
    private readonly BuildState _buildState;

    public SizeOfCodeGen(TypeRef type, BuildState buildState)
    {
        _type = type;
        _buildState = buildState;
    }

    public ValueRef CodeGen(CodeGenContext context)
    {
        return ValueRef.ConstI32((int)_type.AbiSize(context.LlvmInfo), context.LlvmInfo);
    }

    public ValueRef? GetAddress(CodeGenContext context) => null;

    public TypeRef Type(AnalysisContext context) => context.Primitives.I32;

    public VariableInfo? GetVarInfo(AnalysisContext context) => null;

    public CompTimeValue? AsCompTimeValue(AnalysisContext analysisContext) => null;

    public bool Returns(Primitives primitives) => false;

    public bool Branches(Primitives primitives) => false;

    public bool IsAddressable() => false;

    public unsafe TypedExpression* AsTypedExpression(AnalysisContext context, MetaAllocator allocator, LlvmInfo llvmInfo)
    {
        var expr = new TypedSizeOfExpr
        {
            Type = context.Reflection.GetAnalysisType(_type, context.ModuleContext, allocator, llvmInfo),
        };

        return TypedExpression.Create(
            context,
            allocator,
            llvmInfo,
            Type(context),
            _buildState,
            expr,
            TypedExpr.TypedExprKind.SizeOf);
    }
}

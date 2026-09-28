using Raptor.Compilation.Ast;
using Raptor.Compilation.Ast.Abstractions;
using Raptor.Compilation.BuildLogging;
using Raptor.Compilation.LlvmWrappers;
using Raptor.Compilation.Meta;
using Raptor.Compilation.Variables;

namespace Raptor.Compilation.CodeGen;

public class FloatConstantCodeGen : ICodeGen
{
    private readonly float _value;
    private readonly BuildState _buildState;

    public FloatConstantCodeGen(float value, BuildState buildState)
    {
        _value = value;
        _buildState = buildState;
    }

    public ValueRef CodeGen(CodeGenContext context)
    {
        return ValueRef.ConstF32(_value, context.LlvmInfo);
    }

    public ValueRef? GetAddress(CodeGenContext context) => null;

    public TypeRef Type(AnalysisContext context) => context.ModuleContext.F32;

    public VariableInfo? GetVarInfo(AnalysisContext context) => null;

    public CompTimeValue? AsCompTimeValue(AnalysisContext context)
    {
        return new CompTimeValue(_value, Type(context), context.ModuleContext);
    }

    public bool Returns(Primitives primitives) => false;

    public bool Branches(Primitives primitives) => false;

    public bool IsAddressable() => false;

    public unsafe TypedExpression* AsTypedExpression(AnalysisContext context, MetaAllocator allocator, LlvmInfo llvmInfo)
    {
        var expr = new TypedFloatExpr
        {
            Value = _value,
        };

        return TypedExpression.Create(
            context,
            allocator,
            llvmInfo,
            Type(context),
            _buildState,
            expr,
            TypedExpr.TypedExprKind.FloatConstant);
    }
}

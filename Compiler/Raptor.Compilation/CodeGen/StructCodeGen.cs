using Raptor.Compilation.Ast;
using Raptor.Compilation.Ast.Abstractions;
using Raptor.Compilation.BuildLogging;
using Raptor.Compilation.LlvmWrappers;
using Raptor.Compilation.Meta;
using Raptor.Compilation.Utility;
using Raptor.Compilation.Variables;

namespace Raptor.Compilation.CodeGen;

public class StructCodeGen : ICodeGen
{
    private readonly TypeRef _typeRef;
    private readonly ICodeGen[] _operatorOverloads;
    private readonly BuildState _buildState;

    public StructCodeGen(TypeRef typeRef, ICodeGen[] operatorOverloads, BuildState buildState)
    {
        _typeRef = typeRef;
        _operatorOverloads = operatorOverloads;
        _buildState = buildState;
    }

    public ValueRef CodeGen(CodeGenContext context)
    {
        // Just to make sure this gets called at least once, in case this is defined in a library but not used in it.
        _typeRef.ToLlvm(context.LlvmInfo);

        foreach (ICodeGen operatorOverload in _operatorOverloads)
        {
            operatorOverload.CodeGen(context);
        }

        return ValueRef.ConstBool(false, context.LlvmInfo);
    }

    public ValueRef? GetAddress(CodeGenContext context) => null;

    public TypeRef Type(AnalysisContext context) => context.Primitives.Void;

    public VariableInfo? GetVarInfo(AnalysisContext context) => null;

    public CompTimeValue? AsCompTimeValue(AnalysisContext analysisContext) => null;

    public bool Returns(Primitives primitives) => false;

    public bool Branches(Primitives primitives) => false;

    public bool IsAddressable() => false;

    public unsafe TypedExpression* AsTypedExpression(AnalysisContext context, MetaAllocator allocator, LlvmInfo llvmInfo)
    {
        var expr = new TypedStructExpr
        {
            Type = context.Reflection.GetAnalysisType(_typeRef, context.ModuleContext, allocator, llvmInfo),
            OperatorOverloads = _operatorOverloads.ToAnalysisSlice(allocator, context, llvmInfo),
        };

        return TypedExpression.Create(
            context,
            allocator,
            llvmInfo,
            Type(context),
            _buildState,
            expr,
            TypedExpr.TypedExprKind.Struct);
    }
}

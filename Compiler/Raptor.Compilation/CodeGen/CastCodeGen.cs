using Raptor.Compilation.Ast;
using Raptor.Compilation.Ast.Abstractions;
using Raptor.Compilation.BuildLogging;
using Raptor.Compilation.LlvmWrappers;
using Raptor.Compilation.Meta;
using Raptor.Compilation.Modules;
using Raptor.Compilation.Variables;

namespace Raptor.Compilation.CodeGen;

public class CastCodeGen : ICodeGen
{
    private readonly ICodeGen _toCast;
    private readonly TypeRef _toCastTo;

    private readonly Struct? _toCastStruct;

    private readonly BuildState _buildState;

    public CastCodeGen(ICodeGen toCast, TypeRef toCastTo, Struct? toCastStruct, BuildState buildState)
    {
        _toCast = toCast;
        _toCastTo = toCastTo;
        _toCastStruct = toCastStruct;
        _buildState = buildState;
    }

    public ValueRef CodeGen(CodeGenContext context)
    {
        context.Builder.EmitLocation(_buildState.Location, context.DebugScope);

        if (_toCastStruct != null)
        {
            ValueRef toCastPtr = _toCast.GetAddress(context)
                ?? throw new CompilerException("Non-addressable enum was passed through to the CastExpr code generation phase.");

            context.Builder.EmitLocation(_buildState.Location, context.DebugScope);
            return toCastPtr.StructGep(context.Builder, 0, context.Primitives.I32).Load(context.Builder);
        }

        ValueRef toCast = _toCast.CodeGen(context);
        TypeRef toCastTo = _toCastTo;

        if (toCastTo.IsPointer())
        {
            return toCast.PointerCast(context.Builder, toCastTo, "pointerCast", context.LlvmInfo);
        }

        if (toCastTo.IsFloat())
        {
            return toCast.FloatCast(context.Builder, toCastTo, "floatcast");
        }

        return toCast.IntCast(context.Builder, toCastTo, "intcast");
    }

    public ValueRef? GetAddress(CodeGenContext context) => null;

    public TypeRef Type(AnalysisContext context)
    {
        return _toCastTo;
    }

    public VariableInfo? GetVarInfo(AnalysisContext context) => null;

    public CompTimeValue? AsCompTimeValue(AnalysisContext analysisContext) => null;

    public bool Returns(Primitives primitives) => false;

    public bool Branches(Primitives primitives) => false;

    public bool IsAddressable() => false;

    public unsafe TypedExpression* AsTypedExpression(AnalysisContext context, MetaAllocator allocator, LlvmInfo llvmInfo)
    {
        var expr = new TypedCastExpr
        {
            Expr = _toCast.AsTypedExpression(context, allocator, llvmInfo),
            ToCastTo = context.Reflection.GetAnalysisType(_toCastTo, context.ModuleContext, allocator, llvmInfo),
        };

        return TypedExpression.Create(
            context,
            allocator,
            llvmInfo,
            Type(context),
            _buildState,
            expr,
            TypedExpr.TypedExprKind.Cast);
    }
}

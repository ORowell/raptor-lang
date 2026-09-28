using Raptor.Compilation.Ast;
using Raptor.Compilation.Ast.Abstractions;
using Raptor.Compilation.BuildLogging;
using Raptor.Compilation.Lexing;
using Raptor.Compilation.LlvmWrappers;
using Raptor.Compilation.Meta;
using Raptor.Compilation.Variables;
using System.Xml.Linq;

namespace Raptor.Compilation.CodeGen;

public class BinaryBitwiseCodeGen : ICodeGen
{
    private readonly ICodeGen _lhs;
    private readonly ICodeGen _rhs;
    private readonly int _op;

    private readonly BuildState _buildState;

    public BinaryBitwiseCodeGen(ICodeGen lhs, ICodeGen rhs, int op, BuildState buildState)
    {
        _lhs = lhs;
        _rhs = rhs;
        _op = op;
        _buildState = buildState;
    }

    public ValueRef CodeGen(CodeGenContext context)
    {
        context.Builder.EmitLocation(_buildState.Location, context.DebugScope);

        ValueRef lhs = _lhs.CodeGen(context);
        ValueRef rhs = _rhs.CodeGen(context);

        return _op switch
        {
            Tokens.BitAnd => lhs.And(context.Builder, rhs),
            Tokens.BitOr => lhs.Or(context.Builder, rhs),
            Tokens.BitXor => lhs.Xor(context.Builder, rhs),
            Tokens.BitShiftLeft => lhs.BitwiseShiftLeft(context.Builder, rhs),
            Tokens.BitShiftRight => lhs.BitwiseShiftRight(context.Builder, rhs),
            _ => throw new InvalidOperationException($"Invalid binary bitwise operator: {_op}")
        };
    }

    public ValueRef? GetAddress(CodeGenContext context) => null;

    public TypeRef Type(AnalysisContext context) => _lhs.Type(context);

    public VariableInfo? GetVarInfo(AnalysisContext context) => null;

    public CompTimeValue? AsCompTimeValue(AnalysisContext analysisContext) => null;

    public bool Returns(Primitives primitives) => false;

    public bool Branches(Primitives primitives) => false;

    public bool IsAddressable() => false;

    public unsafe TypedExpression* AsTypedExpression(AnalysisContext context, MetaAllocator allocator, LlvmInfo llvmInfo)
    {
        var expr = new TypedBinaryBitwiseExpr
        {
            Left = _lhs.AsTypedExpression(context, allocator, llvmInfo),
            Right = _rhs.AsTypedExpression(context, allocator, llvmInfo),
            Operator = _op switch
            {
                Tokens.BitAnd => BinaryBitwiseOperator.BitAnd,
                Tokens.BitOr => BinaryBitwiseOperator.BitOr,
                Tokens.BitXor => BinaryBitwiseOperator.BitXor,
                Tokens.BitShiftLeft => BinaryBitwiseOperator.BitShiftLeft,
                Tokens.BitShiftRight => BinaryBitwiseOperator.BitShiftRight,
                _ => throw new InvalidOperationException($"Invalid binary bitwise operator: {_op}")
            }
        };

        return TypedExpression.Create(
            context,
            allocator,
            llvmInfo,
            Type(context),
            _buildState,
            expr,
            TypedExpr.TypedExprKind.BinaryBitwise);
    }
}

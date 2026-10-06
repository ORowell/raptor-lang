using Raptor.Compilation.Ast;
using Raptor.Compilation.Ast.Abstractions;
using Raptor.Compilation.BuildLogging;
using Raptor.Compilation.Lexing;
using Raptor.Compilation.LlvmWrappers;
using Raptor.Compilation.Meta;
using Raptor.Compilation.Variables;

namespace Raptor.Compilation.CodeGen;

public class OperatorOverloadCodeGen : ICodeGen
{
    private readonly ICodeGen _lhs;
    private readonly int _op;
    private readonly ICodeGen _callExpr;
    private readonly bool _lhsIsPointer;
    private readonly BuildState _buildState;

    public OperatorOverloadCodeGen(
        ICodeGen lhs,
        int op,
        ICodeGen callExpr,
        bool lhsIsPointer,
        BuildState buildState)
    {
        _lhs = lhs;
        _op = op;
        _callExpr = callExpr;
        _lhsIsPointer = lhsIsPointer;
        _buildState = buildState;
    }

    public ValueRef CodeGen(CodeGenContext context)
    {
        ValueRef callResult = _callExpr.CodeGen(context);
        if (_op == Tokens.NotEqualsCheck)
        {
            return callResult.Xor(context.Builder, ValueRef.ConstBool(true, context.LlvmInfo));
        }

        if (Tokens.IsCompoundAssignment(_op))
        {
            ValueRef address = _lhsIsPointer
                ? _lhs.CodeGen(context)
                : _lhs.GetAddress(context) ?? throw new CompilerException("Cannot store into non-addressable.");
            address.Store(context.Builder, callResult);
        }

        return callResult;
    }

    public ValueRef? GetAddress(CodeGenContext context) => _callExpr.GetAddress(context);

    public TypeRef Type(AnalysisContext context) => _callExpr.Type(context);

    public VariableInfo? GetVarInfo(AnalysisContext context) => _callExpr.GetVarInfo(context);

    public CompTimeValue? AsCompTimeValue(AnalysisContext analysisContext) => null;

    public bool Returns(Primitives primitives) => false;

    public bool Branches(Primitives primitives) => false;

    public bool IsAddressable() => _callExpr.IsAddressable();

    public unsafe TypedExpression* AsTypedExpression(AnalysisContext context, MetaAllocator allocator, LlvmInfo llvmInfo)
    {
        var expr = new TypedOperatorOverloadExpr
        {
            Op = _op switch
            {
                '+' => BinaryOperator.Plus,
                '-' => BinaryOperator.Minus,
                '*' => BinaryOperator.Multiply,
                '/' => BinaryOperator.Divide,
                '%' => BinaryOperator.Modulo,
                Tokens.EqualsCheck => BinaryOperator.Equals,
                Tokens.NotEqualsCheck => BinaryOperator.NotEquals,
                '<' => BinaryOperator.LessThan,
                '>' => BinaryOperator.GreaterThan,
                Tokens.LessThanOrEqual => BinaryOperator.LessThanOrEqual,
                Tokens.GreaterThanOrEqual => BinaryOperator.GreaterThanOrEqual,
                Tokens.And => BinaryOperator.And,
                Tokens.Or => BinaryOperator.Or,
                Tokens.EmptyIndex => BinaryOperator.EmptyIndex,
                Tokens.PlusEqual => BinaryOperator.PlusEqual,
                Tokens.MinusEqual => BinaryOperator.MinusEqual,
                Tokens.MultiplyEqual => BinaryOperator.MultiplyEqual,
                Tokens.DivideEqual => BinaryOperator.DivideEqual,
                _ => throw new CompilerException("Unexpected binary operator was passed through to code generation phase."),
            },
            Call = _callExpr.AsTypedExpression(context, allocator, llvmInfo),
        };

        return TypedExpression.Create(
            context,
            allocator,
            llvmInfo,
            Type(context),
            _buildState,
            expr,
            TypedExpr.TypedExprKind.OperatorOverload);
    }
}
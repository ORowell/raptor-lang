using Raptor.Compilation.Ast;
using Raptor.Compilation.Ast.Abstractions;
using Raptor.Compilation.Lexing;
using Raptor.Compilation.LlvmWrappers;
using Raptor.Compilation.Variables;

namespace Raptor.Compilation.CodeGen;

public class OperatorOverloadCodeGen : ICodeGen
{
    private readonly ICodeGen _lhs;
    private readonly int _op;
    private readonly ICodeGen _callExpr;
    private readonly bool _lhsIsPointer;

    public OperatorOverloadCodeGen(
        ICodeGen lhs,
        int op,
        ICodeGen callExpr,
        bool lhsIsPointer)
    {
        _lhs = lhs;
        _op = op;
        _callExpr = callExpr;
        _lhsIsPointer = lhsIsPointer;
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
}
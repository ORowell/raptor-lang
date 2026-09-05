using Raptor.Compilation.BuildLogging;
using Raptor.Compilation.CodeGen;
using Raptor.Compilation.Lexing;
using Raptor.Compilation.LlvmWrappers;

namespace Raptor.Compilation.Ast;

public class BinaryBitwiseExpr : IExpr
{
    private readonly IExpr _lhs;
    private readonly IExpr _rhs;
    private readonly int _op;

    private readonly BuildState _buildState;

    public BinaryBitwiseExpr(IExpr lhs, IExpr rhs, int op, BuildState buildState)
    {
        _lhs = lhs;
        _rhs = rhs;
        _op = op;
        _buildState = buildState;
    }

    public ICodeGen Analyse(AnalysisContext context, bool forStore)
    {
        ICodeGen lhs = _lhs.Analyse(context, false);
        ICodeGen rhs = _rhs.Analyse(context, false);

        TypeRef lhsType = lhs.Type(context);
        TypeRef rhsType = rhs.Type(context);

        if (!lhsType.IsInt() || lhsType != rhsType)
        {
            _buildState.Add(
                LogRepo.InvalidBitwiseOperation,
                "Bitwise and, or, xor, shift left, and shift right require both sides to be same size integer values.");
            return new NoCodeGen(context.ModuleContext.I32);
        }

        if(_op != Tokens.BitAnd && _op != Tokens.BitOr && _op != Tokens.BitXor && _op != Tokens.BitShiftLeft && _op != Tokens.BitShiftRight)
        {
            _buildState.Add(
                LogRepo.InvalidBitwiseOperation,
                $"Invalid binary bitwise operator: {Tokens.ToString(_op)}");
            return new NoCodeGen(context.ModuleContext.I32);
        }

        return new BinaryBitwiseCodeGen(lhs, rhs, _op, _buildState);
    }

}

using Raptor.Compilation.BuildLogging;
using Raptor.Compilation.CodeGen;
using Raptor.Compilation.LlvmWrappers;
using Raptor.Compilation.Parsing;
using Raptor.Compilation.Variables;

namespace Raptor.Compilation.Ast;

public class StoreExpr : IExpr
{
    private readonly IExpr _lhs;
    private readonly IExpr _rhs;

    private readonly BuildState _buildState;

    public StoreExpr(IExpr lhs, IExpr rhs, BuildState buildState)
    {
        _lhs = lhs;
        _rhs = rhs;
        _buildState = buildState;
    }

    public ICodeGen Analyse(AnalysisContext context, bool forStore)
    {
        if(!context.ValidateLevel(ExprLevel.InsideFunction, _buildState))
        {
            return new NoCodeGen(context.Primitives.Unknown);
        }

        ICodeGen lhs = _lhs.Analyse(context, true);
        ICodeGen rhs = _rhs.Analyse(context, false);

        return Analyse(context, _lhs, lhs, rhs, _buildState);
    }

    public static ICodeGen Analyse(
        AnalysisContext context,
        IExpr lhsExpr,
        ICodeGen lhs,
        ICodeGen rhs,
        BuildState buildState)
    {
        if (!lhs.IsAddressable())
        {
            buildState.Add(LogRepo.InvalidStore, "Can not store into this expression.");
            return new NoCodeGen(lhs.Type(context));
        }

        TypeRef lhsType = lhs.Type(context);
        TypeRef rhsType = rhs.Type(context);

        if (!rhsType.ValidateMatches(lhsType, false))
        {
            buildState.Add(
                LogRepo.InvalidStore,
                $"Types do not match for store. Expected {lhsType.DisplayString()} but found {rhsType.DisplayString()}.");
        }

        VariableInfo? lhsInfo = lhs.GetVarInfo(context);
        if (lhsInfo != null)
        {
            lhsInfo.ValidateMutation(buildState);
        }
        else if (lhsExpr is DereferenceExpr)
        {
            if (!lhsType.Mut)
            {
                buildState.Add(LogRepo.InvalidMutation, "Can not reassign a non-mut variable.");
            }
        }
        else if (!lhsType.Mut)
        {
            buildState.Add(LogRepo.InvalidMutation, "Can not reassign a non-mut variable.");
        }

        return new StoreCodeGen(lhs, rhs, buildState);
    }
}

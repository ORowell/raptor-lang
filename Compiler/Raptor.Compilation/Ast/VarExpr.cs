using Raptor.Compilation.BuildLogging;
using Raptor.Compilation.CodeGen;
using Raptor.Compilation.LlvmWrappers;
using Raptor.Compilation.Parsing;

namespace Raptor.Compilation.Ast;

public class VarExpr : IExpr
{
    private readonly string _variableName;
    private readonly bool _mut;
    private readonly IExpr _rhs;

    private readonly BuildState _buildState;

    public VarExpr(string variableName, bool mut, IExpr rhs, BuildState buildState)
    {
        _variableName = variableName;
        _mut = mut;
        _rhs = rhs;
        _buildState = buildState;
    }

    public ICodeGen Analyse(AnalysisContext context, bool forStore)
    {
        if (!context.ValidateLevel(ExprLevel.InsideFunction, _buildState))
        {
            return new NoCodeGen(context.Primitives.Unknown);
        }

        ICodeGen rhs = _rhs.Analyse(context, forStore);

        TypeRef rhsType = rhs.Type(context);
        TypeRef type = _mut ? rhsType.Mutable() : rhsType.Immutable();

        var variableDeclarationExpr = new VariableDeclarationExpr(
            _variableName,
            new TypeDescription(type, _buildState),
            _buildState);

        ICodeGen lhs = variableDeclarationExpr.Analyse(context, true);

        return StoreExpr.Analyse(context, variableDeclarationExpr, lhs, rhs, _buildState);
    }

}

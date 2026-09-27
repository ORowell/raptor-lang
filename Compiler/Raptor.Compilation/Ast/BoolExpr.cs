using Raptor.Compilation.BuildLogging;
using Raptor.Compilation.CodeGen;

namespace Raptor.Compilation.Ast;

public class BoolExpr : IExpr
{
    private readonly bool _value;
    private readonly BuildState _buildState;

    public BoolExpr(bool value, BuildState buildState)
    {
        _value = value;
        _buildState = buildState;
    }

    public ICodeGen Analyse(AnalysisContext context, bool forStore)
    {
        return new BoolCodeGen(_value, _buildState);
    }
}

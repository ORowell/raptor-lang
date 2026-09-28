using Raptor.Compilation.BuildLogging;
using Raptor.Compilation.CodeGen;

namespace Raptor.Compilation.Ast;

public class FloatConstantExpr : IExpr
{
    private readonly float _value;
    private readonly BuildState _buildState;

    public FloatConstantExpr(float value, BuildState buildState)
    {
        _value = value;
        _buildState = buildState;
    }

    public ICodeGen Analyse(AnalysisContext context, bool forStore)
    {
        return new FloatConstantCodeGen(_value, _buildState);
    }
}

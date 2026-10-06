using Raptor.Compilation.BuildLogging;
using Raptor.Compilation.CodeGen;

namespace Raptor.Compilation.Ast;

public class IntegerConstantExpr : IExpr
{
    private readonly int _value;
    private readonly BuildState _buildState;

    public IntegerConstantExpr(int value, BuildState buildState)
    {
        _value = value;
        _buildState = buildState;
    }

    public int AsConstant() => _value;

    public ICodeGen Analyse(AnalysisContext context, bool forStore)
    {
        return new IntegerConstantCodeGen(_value, _buildState);
    }
}

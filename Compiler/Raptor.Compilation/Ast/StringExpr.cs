using Raptor.Compilation.BuildLogging;
using Raptor.Compilation.CodeGen;

namespace Raptor.Compilation.Ast;

public class StringExpr : IExpr
{
    private readonly string _str;
    private readonly BuildState _buildState;

    public StringExpr(string str, BuildState buildState)
    {
        _str = str;
        _buildState = buildState;
    }

    public ICodeGen Analyse(AnalysisContext context, bool forStore)
    {
        return new StringCodeGen(_str, _buildState);
    }
}

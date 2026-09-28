using Raptor.Compilation.BuildLogging;
using Raptor.Compilation.CodeGen;

namespace Raptor.Compilation.Ast;

public class DeferExpr : IExpr
{
    private readonly IExpr _toRun;
    private readonly BuildState _buildState;

    public DeferExpr(IExpr toRun, BuildState buildState)
    {
        _toRun = toRun;
        _buildState = buildState;
    }

    public ICodeGen Analyse(AnalysisContext context, bool forStore)
    {
        return new DeferCodeGen(_toRun.Analyse(context, forStore), _buildState);
    }
}

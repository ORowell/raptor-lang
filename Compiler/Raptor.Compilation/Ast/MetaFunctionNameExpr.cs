using Raptor.Compilation.BuildLogging;
using Raptor.Compilation.CodeGen;
using Raptor.Compilation.Parsing;

namespace Raptor.Compilation.Ast;

internal class MetaFunctionNameExpr : IExpr
{
    private readonly BuildState _buildState;

    public MetaFunctionNameExpr(BuildState buildState)
    {
        _buildState = buildState;
    }

    public ICodeGen Analyse(AnalysisContext context, bool forStore)
    {
        return new MetaFunctionNameCodeGen(_buildState);
    }
}

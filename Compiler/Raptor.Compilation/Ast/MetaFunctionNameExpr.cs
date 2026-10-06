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
        if(!context.ValidateLevel(ExprLevel.InsideFunction, _buildState))
        {
            return new NoCodeGen(context.Primitives.Unknown);
        }

        return new MetaFunctionNameCodeGen(_buildState);
    }
}

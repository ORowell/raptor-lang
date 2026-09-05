using Raptor.Compilation.BuildLogging;
using Raptor.Compilation.CodeGen;
using Raptor.Compilation.Parsing;

namespace Raptor.Compilation.Ast;

public class BreakExpr : IExpr
{
    private readonly BuildState _buildState;

    public BreakExpr(BuildState buildState)
    {
        _buildState = buildState;
    }

    public ICodeGen Analyse(AnalysisContext context, bool forStore)
    {
        if(!context.ValidateLevel(ExprLevel.InsideFunction, _buildState))
        {
            return new NoCodeGen(context.Primitives.Void);
        }

        if (context.Loop == null)
        {
            _buildState.Add(LogRepo.BreakOutsideLoop, "Can not use break outside of a loop.");
            return new NoCodeGen(context.Primitives.Void);
        }

        return new BreakCodeGen(_buildState);
    }
}

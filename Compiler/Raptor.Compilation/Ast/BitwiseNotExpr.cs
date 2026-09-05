using Raptor.Compilation.BuildLogging;
using Raptor.Compilation.CodeGen;

namespace Raptor.Compilation.Ast;

public class BitwiseNotExpr : IExpr
{
    private readonly IExpr _expr;
    private readonly BuildState _buildState;

    public BitwiseNotExpr(IExpr expr, BuildState buildState)
    {
        _expr = expr;
        _buildState = buildState;
    }

    public ICodeGen Analyse(AnalysisContext context, bool forStore)
    {
        ICodeGen expr = _expr.Analyse(context, false);

        if(!expr.Type(context).IsInt())
        {
            _buildState.Add(LogRepo.InvalidBitwiseOperation, "Bitwise not requires an integer.");
            return new NoCodeGen(context.ModuleContext.I32);
        }

        return new BitwiseNotCodeGen(expr, _buildState);
    }

}

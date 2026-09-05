using Raptor.Compilation.BuildLogging;
using Raptor.Compilation.CodeGen;
using Raptor.Compilation.Parsing;

namespace Raptor.Compilation.Ast;

public class GetPtrExpr : IExpr
{
    private readonly IExpr _expr;

    private readonly BuildState _buildState;

    public GetPtrExpr(IExpr expr, BuildState buildState)
    {
        _expr = expr;
        _buildState = buildState;
    }

    public ICodeGen Analyse(AnalysisContext context, bool forStore)
    {
        if(!context.ValidateLevel(ExprLevel.InsideFunction, _buildState))
        {
            return new NoCodeGen(context.Primitives.Void);
        }

        ICodeGen codeGen = _expr.Analyse(context, false);

        if(!codeGen.IsAddressable())
        {
            _buildState.Add(LogRepo.CanNotBeAddressed, "Can not get the address of this expression.");
        }

        return new GetPtrCodeGen(codeGen, _buildState);
    }
}

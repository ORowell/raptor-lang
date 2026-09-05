using Raptor.Compilation.CodeGen;

namespace Raptor.Compilation.Ast;

public class BoolExpr : IExpr
{
    private readonly bool _value;

    public BoolExpr(bool value)
    {
        _value = value;
    }

    public ICodeGen Analyse(AnalysisContext context, bool forStore)
    {
        return new BoolCodeGen(_value);
    }
}

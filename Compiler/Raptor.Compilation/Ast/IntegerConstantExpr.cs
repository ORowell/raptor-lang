using Raptor.Compilation.CodeGen;

namespace Raptor.Compilation.Ast;

public class IntegerConstantExpr : IExpr
{
    private readonly int _value;

    public IntegerConstantExpr(int value)
    {
        _value = value;
    }

    public int AsConstant() => _value;

    public ICodeGen Analyse(AnalysisContext context, bool forStore)
    {
        return new IntegerConstantCodeGen(_value);
    }
}

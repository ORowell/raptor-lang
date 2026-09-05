using Raptor.Compilation.CodeGen;

namespace Raptor.Compilation.Ast;

public class FloatConstantExpr : IExpr
{
    private readonly float _value;

    public FloatConstantExpr(float value)
    {
        _value = value;
    }

    public ICodeGen Analyse(AnalysisContext context, bool forStore)
    {
        return new FloatConstantCodeGen(_value);
    }
}

using Raptor.Compilation.CodeGen;

namespace Raptor.Compilation.Ast;

public class StringExpr : IExpr
{
    private readonly string _str;

    public StringExpr(string str)
    {
        _str = str;
    }

    public ICodeGen Analyse(AnalysisContext context, bool forStore)
    {
        return new StringCodeGen(_str);
    }
}

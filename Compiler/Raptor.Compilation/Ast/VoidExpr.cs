using Raptor.Compilation.CodeGen;

namespace Raptor.Compilation.Ast;

// This should only be returned as a placeholder when there's an error during parsing.
public class VoidExpr : IExpr
{
    public ICodeGen Analyse(AnalysisContext context, bool forStore)
    {
        throw new NotImplementedException();
    }
}

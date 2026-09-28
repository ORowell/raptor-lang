using Raptor.Compilation.BuildLogging;
using Raptor.Compilation.CodeGen;
using Raptor.Compilation.LlvmWrappers;
using Raptor.Compilation.Parsing;

namespace Raptor.Compilation.Ast;

public class SizeofExpr : IExpr
{
    private readonly TypeDescription _type;
    private readonly BuildState _buildState;

    public SizeofExpr(TypeDescription type, BuildState buildState)
    {
        _type = type;
        _buildState = buildState;
    }

    public ICodeGen Analyse(AnalysisContext context, bool forStore)
    {
        TypeRef type = _type.ToType(context.ModuleContext, context.GenericLookup);
        return new SizeOfCodeGen(type, _buildState);
    }

}

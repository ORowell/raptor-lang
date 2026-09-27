using Raptor.Compilation.Ast.Abstractions;
using Raptor.Compilation.BuildLogging;
using Raptor.Compilation.CodeGen;
using Raptor.Compilation.LlvmWrappers;
using Raptor.Compilation.Parsing;

namespace Raptor.Compilation.Ast;

public class DefaultExpr : IExpr
{
    private readonly TypeDescription _type;
    private readonly BuildState _buildState;

    public DefaultExpr(TypeDescription type, BuildState buildState)
    {
        _type = type;
        _buildState = buildState;
    }

    public ICodeGen Analyse(AnalysisContext context, bool forStore)
    {
        TypeRef type = _type.ToType(context.ModuleContext, context.GenericLookup);

        if (!context.UnsafeFlag.HasFlag(UnsafeFlag.Default))
        {
            _buildState.Add(LogRepo.DefaultOutsideUnsafe, "Default must be used within unsafe block.");
        }

        return new DefaultCodeGen(type, _buildState);
    }

}

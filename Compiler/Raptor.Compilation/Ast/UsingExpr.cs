using Raptor.Compilation.BuildLogging;
using Raptor.Compilation.CodeGen;
using Raptor.Compilation.LlvmWrappers;
using Raptor.Compilation.Parsing;

namespace Raptor.Compilation.Ast;

public class UsingExpr : IExpr
{
    private readonly IExpr _newContext;
    private readonly BlockExpr _body;
    private readonly BuildState _buildState;

    public UsingExpr(IExpr newContext, BlockExpr body, BuildState buildState)
    {
        _newContext = newContext;
        _body = body;
        _buildState = buildState;
    }

    public ICodeGen Analyse(AnalysisContext context, bool forStore)
    {
        if(!context.ValidateLevel(ExprLevel.InsideFunction, _buildState))
        {
            return new NoCodeGen(context.Primitives.Void);
        }

        ICodeGen newContext = _newContext.Analyse(context, false);

        TypeRef newContextType = newContext.Type(context);
        if (newContextType != context.ModuleContext.BaseModule().MutContextType())
        {
            _buildState.Add(LogRepo.InvalidUsingBlock, "Using blocks must provide a valid Context value.");
            return new NoCodeGen(context.Primitives.Void);
        }

        if(_body.Analyse(context, false) is not BlockCodeGen body)
        {
            return new NoCodeGen(context.Primitives.Void);
        }

        return new UsingCodeGen(newContext, body, _buildState);
    }
}

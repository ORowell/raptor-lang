using Raptor.Compilation.BuildLogging;
using Raptor.Compilation.CodeGen;
using Raptor.Compilation.Parsing;

namespace Raptor.Compilation.Ast;

public class MetaIfExpr : IExpr
{
    private readonly IExpr _cond;
    private readonly IExpr _ifBody;
    private readonly IExpr? _elseBody;

    private readonly BuildState _buildState;

    public MetaIfExpr(IExpr cond, IExpr ifBody, IExpr? elseBody, BuildState buildState)
    {
        _cond = cond;
        _ifBody = ifBody;
        _elseBody = elseBody;
        _buildState = buildState;
    }

    public ICodeGen Analyse(AnalysisContext context, bool forStore)
    {
        if(!context.ValidateLevel(ExprLevel.InsideFunction, _buildState))
        {
            return new NoCodeGen(context.Primitives.Void);
        }

        ICodeGen analysed = _cond.Analyse(context, false);
        var condVal = analysed.AsCompTimeValue(context);
        if(condVal == null)
        {
            _buildState.Add(LogRepo.ValueNotMeta, "#if requires the condition to be evaluable at compile time");
            return new NoCodeGen(context.Primitives.Void);
        }

        if(condVal.Type != context.Primitives.Bool)
        {
            _buildState.Add(LogRepo.InvalidIfCondition, "#if requires the condition to be a boolean");
            return new NoCodeGen(context.Primitives.Void);
        }

        if(condVal.AsBool(context.ModuleRegistry.Primitives))
        {
            return _ifBody.Analyse(context, false);
        }
        else
        {
            return _elseBody?.Analyse(context, false) ?? new NoCodeGen(context.Primitives.Void);
        }
    }

}

using Raptor.Compilation.BuildLogging;
using Raptor.Compilation.CodeGen;
using Raptor.Compilation.LlvmWrappers;
using Raptor.Compilation.Parsing;

namespace Raptor.Compilation.Ast;

public class NegationExpr : IExpr
{
    private readonly IExpr _expr;
    private readonly BuildState _buildState;

    public NegationExpr(IExpr expr, BuildState buildState)
    {
        _expr = expr;
        _buildState = buildState;
    }

    public ICodeGen Analyse(AnalysisContext context, bool forStore)
    {
        if(!context.ValidateLevel(ExprLevel.InsideFunction, _buildState))
        {
            return new NoCodeGen(context.Primitives.Unknown);
        }

        ICodeGen codeGen = _expr.Analyse(context, false);
        TypeRef type = codeGen.Type(context);

        if(!type.IsInt() && !type.IsFloat())
        {
            _buildState.Add(LogRepo.InvalidBinaryOperation, $"Negation operator is not valid for type {type.DisplayString()}.");
        }

        return new NegationCodeGen(codeGen, _buildState);
    }

}

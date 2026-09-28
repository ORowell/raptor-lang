using Raptor.Compilation.BuildLogging;
using Raptor.Compilation.CodeGen;
using Raptor.Compilation.LlvmWrappers;
using Raptor.Compilation.Parsing;

namespace Raptor.Compilation.Ast;

public class InvertExpr : IExpr
{
    private readonly IExpr _toInvert;
    private readonly BuildState _buildState;

    public InvertExpr(IExpr toInvert, BuildState buildState)
    {
        _toInvert = toInvert;
        _buildState = buildState;
    }

    public ICodeGen Analyse(AnalysisContext context, bool forStore)
    {
        if(!context.ValidateLevel(ExprLevel.InsideFunction, _buildState))
        {
            return new NoCodeGen(context.Primitives.Void);
        }

        ICodeGen codeGen = _toInvert.Analyse(context, false);

        TypeRef type = codeGen.Type(context);
        if (type != context.Primitives.Bool)
        {
            _buildState.Add(LogRepo.InvalidBinaryOperation, "Can not use '!' on a value that is not 'bool'.");
        }

        return new InvertCodeGen(codeGen, _buildState);
    }
}

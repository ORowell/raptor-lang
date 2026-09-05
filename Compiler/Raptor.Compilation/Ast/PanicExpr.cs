using Raptor.Compilation.BuildLogging;
using Raptor.Compilation.CodeGen;
using Raptor.Compilation.LlvmWrappers;
using Raptor.Compilation.Parsing;

namespace Raptor.Compilation.Ast;

public class PanicExpr : IExpr
{
    private readonly IExpr _message;
    private readonly BuildState _buildState;

    public PanicExpr(IExpr message, BuildState buildState)
    {
        _message = message;
        _buildState = buildState;
    }

    public ICodeGen Analyse(AnalysisContext context, bool forStore)
    {
        if(!context.ValidateLevel(ExprLevel.InsideFunction, _buildState))
        {
            return new NoCodeGen(context.Primitives.Void);
        }

        ICodeGen codeGen = _message.Analyse(context, false);

        TypeRef messageType = codeGen.Type(context);
        if (messageType != context.ModuleContext.StringType())
        {
            _buildState.Add(
                LogRepo.InvalidPanic,
                $"Argument for panic should be a string, but found {messageType.DisplayString()}.");
        }

        return new PanicCodeGen(codeGen, _buildState);
    }
}

using Raptor.Compilation.BuildLogging;
using Raptor.Compilation.CodeGen;
using Raptor.Compilation.LlvmWrappers;
using Raptor.Compilation.Parsing;

namespace Raptor.Compilation.Ast;

public class ReturnExpr : IExpr
{
    private readonly IExpr? _toReturn;

    private readonly BuildState _buildState;

    public ReturnExpr(IExpr? toReturn, BuildState buildState)
    {
        _toReturn = toReturn;
        _buildState = buildState;
    }

    public ICodeGen Analyse(AnalysisContext context, bool forStore)
    {
        if(!context.ValidateLevel(ExprLevel.InsideFunction, _buildState))
        {
            return new NoCodeGen(context.Primitives.Void);
        }

        ICodeGen? toReturn = null;
        if (_toReturn != null)
        {
            toReturn = _toReturn.Analyse(context, false);
        }

        if(context.ReturnType == null)
        {
            _buildState.Add(LogRepo.InvalidReturn, "Return statement found outside of function.");
            return new NoCodeGen(context.Primitives.Void);
        }

        TypeRef expectedReturnType = context.ReturnType;

        if (expectedReturnType != context.Primitives.Void && _toReturn == null)
        {
            _buildState.Add(
                LogRepo.InvalidReturn,
                $"Expected value to return of type {expectedReturnType.DisplayString()} but no value was provided.");
            return new NoCodeGen(context.Primitives.Void);
        }

        if (expectedReturnType == context.Primitives.Void && _toReturn != null)
        {
            _buildState.Add(
                LogRepo.InvalidReturn,
                "Unexpected return value provided for function with 'void' return type.");
            return new NoCodeGen(context.Primitives.Void);
        }

        if(toReturn == null)
        {
            return new ReturnCodeGen(toReturn, _buildState);
        }

        TypeRef actualReturnType = toReturn.Type(context);
        if(!actualReturnType.ValidateMatches(expectedReturnType, false))
        {
            _buildState.Add(
                LogRepo.InvalidReturn,
                $"Value returned did not match return type of function. Expected {expectedReturnType.DisplayString()} but found {actualReturnType.DisplayString()}.");
        }

        return new ReturnCodeGen(toReturn, _buildState);
    }
}

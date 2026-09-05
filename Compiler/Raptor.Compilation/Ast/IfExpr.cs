using Raptor.Compilation.Ast.Abstractions;
using Raptor.Compilation.BuildLogging;
using Raptor.Compilation.CodeGen;
using Raptor.Compilation.LlvmWrappers;
using Raptor.Compilation.Parsing;
using Raptor.Compilation.Utility;
using Raptor.Compilation.Variables;

namespace Raptor.Compilation.Ast;

public class IfExpr : IExpr
{
    private readonly IExpr _cond;
    private readonly IExpr _ifBody;
    private readonly IExpr? _elseBody;

    private readonly BuildState _buildState;
    private readonly BuildState _endBuildState;

    public IfExpr(IExpr cond, IExpr body, IExpr? elseBody, BuildState buildState, BuildState endBuildState)
    {
        _cond = cond;
        _ifBody = body;
        _elseBody = elseBody;
        _buildState = buildState;
        _endBuildState = endBuildState;
    }

    public ICodeGen Analyse(AnalysisContext context, bool forStore)
    {
        if(!context.ValidateLevel(ExprLevel.InsideFunction, _buildState))
        {
            return new NoCodeGen(context.Primitives.Void);
        }

        Dictionary<string, OldVarInfo> initStates = context.VarInfos.ToDictionary(
            x => x.Key,
            x => new OldVarInfo(x.Value.Initialised));

        VariableInfos condVarInfos = context.VarInfos.CloneForNewScope(false);
        ICodeGen cond = _cond.Analyse(context.WithVarInfos(condVarInfos), false);

        Dictionary<string, OldVarInfo> postCondInitStates = condVarInfos.ToDictionary(
            x => x.Key,
            x => new OldVarInfo(x.Value.Initialised));

        VariableInfos ifVarInfos = condVarInfos.CloneForNewScope(false);

        ICodeGen ifBody = _ifBody.Analyse(context.WithVarInfos(ifVarInfos), false);
        bool ifReturns = ifBody.Returns(context.Primitives) && _elseBody == null;

        var maybeInits = new HashSet<string>();
        foreach (KeyValuePair<string, VariableInfo> pair in ifVarInfos.Where(x => initStates.ContainsKey(x.Key)))
        {
            string variableName = pair.Key;
            VariableInfo varInfo = pair.Value;

            if (varInfo.IsInitialised() && initStates[variableName].Initialised == Possible.No)
            {
                varInfo.Initialised = Possible.No;
                maybeInits.Add(variableName);
            }
        }

        if (_elseBody == null)
        {
            foreach (string varName in maybeInits)
            {
                context.VarInfos.Get(varName).Initialised = Possible.Maybe;
            }

            return new IfCodeGen(
                cond,
                ifBody,
                null,
                _buildState,
                _endBuildState);
        }

        VariableInfos elseVarInfos = condVarInfos.CloneForNewScope(false);
        ICodeGen elseBody = _elseBody.Analyse(context.WithVarInfos(elseVarInfos), false);

        foreach (KeyValuePair<string, VariableInfo> pair in elseVarInfos.Where(x => initStates.ContainsKey(x.Key)))
        {
            string variableName = pair.Key;
            VariableInfo varInfo = pair.Value;

            if (varInfo.IsInitialised() && initStates[variableName].Initialised == Possible.No)
            {
                varInfo.Initialised = maybeInits.Contains(variableName) ? Possible.Yes : Possible.Maybe;
                maybeInits.Remove(variableName);
            }
        }

        TypeRef type = cond.Type(context);
        if (type != context.Primitives.Bool)
        {
            _buildState.Add(
                LogRepo.InvalidIfCondition,
                $"Expected if condition to be of type '{context.Primitives.Bool.DisplayString()}' but found '{type.DisplayString()}'.");
        }

        return new IfCodeGen(
            cond,
            ifBody,
            elseBody,
            _buildState,
            _endBuildState);
    }

    public bool IsAddressable() => false;
}

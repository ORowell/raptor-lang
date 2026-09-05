using Raptor.Compilation.BuildLogging;
using Raptor.Compilation.CodeGen;
using Raptor.Compilation.Parsing;

namespace Raptor.Compilation.Ast;

public class VariableExpr : IExpr
{
    private readonly string _name;

    private readonly BuildState _buildState;

    public VariableExpr(string name, BuildState buildState)
    {
        _name = name;
        _buildState = buildState;
    }

    public ICodeGen Analyse(AnalysisContext context, bool forStore)
    {
        if(!context.ValidateLevel(ExprLevel.InsideFunction, _buildState))
        {
            return new NoCodeGen(context.Primitives.Unknown);
        }

        if (context.VarInfos.Contains(_name))
        {
            if (!forStore)
            {
                context.VarInfos.Get(_name).ValidateUse(_buildState);
            }

            return new VariableCodeGen(_name);
        }
        else
        {
            var functionLookup = new FunctionLookupExpr(_name, _buildState);
            return functionLookup.Analyse(context, false);
        }
    }
}

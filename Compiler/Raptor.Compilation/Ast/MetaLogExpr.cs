using Raptor.Compilation.BuildLogging;
using Raptor.Compilation.CodeGen;
using Raptor.Compilation.Variables;

namespace Raptor.Compilation.Ast;

internal class MetaLogExpr : IExpr
{
    private readonly BuildLogLevel? _logLevel;
    private readonly string _str;
    private readonly BuildState _buildState;

    public MetaLogExpr(BuildLogLevel? logLevel, string str, BuildState buildState)
    {
        _logLevel = logLevel;
        _str = str;
        _buildState = buildState;
    }

    public ICodeGen Analyse(AnalysisContext context, bool forStore)
    {
        if (_logLevel == null)
        {
            _buildState.BuildLogs.Logger.Log(_str);
        }
        else
        {
            _buildState.Add(LogRepo.MetaLog, _str, _logLevel);
        }

        return new NoCodeGen(context.Primitives.Void);
    }

    public VariableInfo? GetVarInfo(AnalysisContext context)
    {
        return null;
    }

}

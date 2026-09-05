using Raptor.Compilation.BuildLogging;
using Raptor.Compilation.CodeGen;
using Raptor.Compilation.CodeGen.Abstractions;

namespace Raptor.Compilation.Ast.Abstractions;

public class SwitchBlock
{
    private readonly IExpr[] _ast;
    private readonly BuildState _buildState;

    public SwitchBlock(IExpr[] ast, BuildState buildState)
    {
        _ast = ast;
        _buildState = buildState;
    }

    public SwitchBlockCodeGen Analyse(AnalysisContext context)
    {
        ICodeGen[] body = BlockUtility.AnalyseBlock(_ast, context, _buildState);
        return new SwitchBlockCodeGen(body, _buildState);
    }
}

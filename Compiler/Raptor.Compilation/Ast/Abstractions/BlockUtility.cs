using Raptor.Compilation.BuildLogging;
using Raptor.Compilation.CodeGen;
using Raptor.Compilation.LlvmWrappers;
using Raptor.Compilation.Modules;

namespace Raptor.Compilation.Ast.Abstractions;

public static class BlockUtility
{
    public static void Analyse(
        IExpr[] ast,
        AnalysisContext context,
        BuildState buildState)
    {
        for (int i = 0; i < ast.Length; i++)
        {
            IExpr expr = ast[i];

            ICodeGen codeGen = expr.Analyse(context, false);

            if (codeGen.Returns(context.Primitives) && i != ast.Length - 1)
            {
                buildState.Add(LogRepo.UnreachableCode, "Return must be the last element of a block.");
            }
        }
    }

    public static ICodeGen[] AnalyseBlock(
        IExpr[] ast,
        AnalysisContext context,
        BuildState buildState)
    {
        var codeGens = new List<ICodeGen>();
        for (int i = 0; i < ast.Length; i++)
        {
            IExpr expr = ast[i];

            ICodeGen codeGen = expr.Analyse(context, false);
            codeGens.Add(codeGen);

            if (codeGen.Returns(context.Primitives) && i != ast.Length - 1)
            {
                buildState.Add(LogRepo.UnreachableCode, "Return must be the last element of a block.");
            }
        }

        if (!codeGens.Any(x => x.Branches(context.Primitives)))
        {
            return codeGens.ToArray();
        }

        return codeGens.ToArray();
    }

    public static void CodeGen(
        CodeGenContext context,
        ICodeGen[] ast,
        bool withStackSave,
        bool branches)
    {
        ValueRef? saved = null;
        if (withStackSave)
        {
            Function stackSave = context.ModuleRegistry.GetStackSave();
            saved = stackSave.Call(context.Builder, new ValueRef[0]);
        }

        foreach (ICodeGen expr in ast)
        {
            expr.CodeGen(context);
        }

        if(!branches)
        {
            context.Scope.RunDefersForScope(context);
        }

        if (saved != null && !branches)
        {
            Function stackRestore = context.ModuleRegistry.GetStackRestore();
            stackRestore.Call(context.Builder, [saved]);
        }
    }
}

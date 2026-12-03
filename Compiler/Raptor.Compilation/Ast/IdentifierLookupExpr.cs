using Raptor.Compilation.Ast.Abstractions;
using Raptor.Compilation.BuildLogging;
using Raptor.Compilation.CodeGen;
using Raptor.Compilation.Modules;
using Raptor.Compilation.Variables;

namespace Raptor.Compilation.Ast;

public class IdentifierLookupExpr : IExpr
{
    private readonly BuildState _buildState;

    public IdentifierLookupExpr(string name, BuildState buildState)
    {
        Name = name;
        _buildState = buildState;
    }

    public string Name { get; }

    public ICodeGen Analyse(AnalysisContext context, bool forStore)
    {
        if (context.VarInfos.Contains(Name))
        {
            VariableInfo varInfo = context.VarInfos.Get(Name);

            if (!forStore)
            {
                varInfo.ValidateUse(_buildState);
            }

            return new VariableCodeGen(Name, varInfo.Type, _buildState);
        }
        else
        {
            return AnalyseGlobal(context);
        }
    }

    private ICodeGen AnalyseGlobal(AnalysisContext context)
    {
        Function[] functions = context.ModuleContext.GetFunctions(Name, context.GenericLookup.SourcePackage)
            .Where(x => x.Access == AccessModifier.Public || x.Access == AccessModifier.Export || context.ModuleContext.ModuleName().IsWithin(x.ModuleName))
            .ToArray();

        GlobalVariable[] globalVariables = context.ModuleContext.GetGlobalVariable(Name, context.GenericLookup.SourcePackage)
            .Where(x => x.Access == AccessModifier.Public || x.Access == AccessModifier.Export || context.ModuleContext.ModuleName().IsWithin(x.ModuleName))
            .ToArray();

        int combinedLength = functions.Length + globalVariables.Length;

        if (combinedLength == 0)
        {
            _buildState.Add(LogRepo.UnknownVariableOrFunction, $"Could not find variable or function named '{Name}'");
            return new NoCodeGen(context.Primitives.Unknown);
        }

        if (combinedLength > 1)
        {
            _buildState.Add(
                LogRepo.AmbiguousFunctionOrVariable,
                $"Ambigious function referenced: '{Name}'. Found {functions.Length} matches.");
            return new NoCodeGen(context.Primitives.Unknown);
        }

        if (globalVariables.Length == 1)
        {
            return new GlobalVariableUseCodeGen(globalVariables[0], _buildState);
        }

        if (functions[0].ExternSource != ExternSource.Raptor && functions[0].ExternSource != ExternSource.None)
        {
            _buildState.Add(LogRepo.InvalidFunctionPointer, "Can not use an extern function as a function pointer.");
            return new NoCodeGen(context.Primitives.Unknown);
        }

        Function func = functions[0];

        if (func.Unsafe && !context.UnsafeFlag.HasFlag(UnsafeFlag.CallUnsafe))
        {
            _buildState.Add(
                LogRepo.UseUnsafeFunctionOutsideUnsafe,
                $"Can not use '{func.Name}' outside of an unsafe block, as the function is marked as unsafe.");
        }

        if(func.OptionalArgs.Length > 0)
        {
            _buildState.Add(LogRepo.InvalidFunctionPointer, $"Cannot take a function pointer to '{func.Name}' because it has optional arguments.");
        }

        return new FunctionLookupCodeGen(func, _buildState);
    }
}

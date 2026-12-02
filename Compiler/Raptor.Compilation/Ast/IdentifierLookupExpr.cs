using Raptor.Compilation.Ast.Abstractions;
using Raptor.Compilation.BuildLogging;
using Raptor.Compilation.CodeGen;
using Raptor.Compilation.Modules;
using Raptor.Compilation.Parsing;
using Raptor.Compilation.Variables;

namespace Raptor.Compilation.Ast;

public class IdentifierLookupExpr : IExpr
{
    private readonly string _name;

    private readonly BuildState _buildState;

    public IdentifierLookupExpr(string name, BuildState buildState)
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
            VariableInfo varInfo = context.VarInfos.Get(_name);

            if (!forStore)
            {
                varInfo.ValidateUse(_buildState);
            }

            return new VariableCodeGen(_name, varInfo.Type, _buildState);
        }
        else
        {
            return AnalyseGlobal(context);
        }
    }

    private ICodeGen AnalyseGlobal(AnalysisContext context)
    {
        if (!context.ValidateLevel(ExprLevel.InsideFunction, _buildState))
        {
            return new NoCodeGen(context.Primitives.Void);
        }

        Function[] functions = context.ModuleContext.GetFunctions(_name, context.GenericLookup.SourcePackage)
            .Where(x => x.Access == AccessModifier.Public || x.Access == AccessModifier.Export || context.ModuleContext.ModuleName().IsWithin(x.ModuleName))
            .ToArray();

        GlobalVariable[] globalVariables = context.ModuleContext.GetGlobalVariable(_name, context.GenericLookup.SourcePackage)
            .Where(x => x.Access == AccessModifier.Public || x.Access == AccessModifier.Export || context.ModuleContext.ModuleName().IsWithin(x.ModuleName))
            .ToArray();

        int combinedLength = functions.Length + globalVariables.Length;

        if (combinedLength == 0)
        {
            _buildState.Add(LogRepo.UnknownVariableOrFunction, $"Could not find variable or function named '{_name}'");
            return new NoCodeGen(context.Primitives.Unknown);
        }

        if (combinedLength > 1)
        {
            _buildState.Add(
                LogRepo.AmbiguousFunctionOrVariable,
                $"Ambigious function referenced: '{_name}'. Found {functions.Length} matches.");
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

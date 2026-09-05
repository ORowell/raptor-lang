using Raptor.Compilation.Ast.Abstractions;
using Raptor.Compilation.BuildLogging;
using Raptor.Compilation.CodeGen;
using Raptor.Compilation.LlvmWrappers;
using Raptor.Compilation.Modules;
using Raptor.Compilation.Parsing;

namespace Raptor.Compilation.Ast;

public class FunctionLookupExpr : IExpr
{
    private readonly string _functionName;
    private readonly BuildState _buildState;

    public FunctionLookupExpr(string functionName, BuildState buildState)
    {
        _functionName = functionName;
        _buildState = buildState;
    }

    public ICodeGen Analyse(AnalysisContext context, bool forStore)
    {
        if(!context.ValidateLevel(ExprLevel.InsideFunction, _buildState))
        {
            return new NoCodeGen(context.Primitives.Void);
        }

        Function[] functions = context.ModuleContext.GetFunctions(_functionName)
            .Where(x => x.Access == AccessModifier.Public || x.Access == AccessModifier.Export || x.ModuleName.Matches(context.ModuleContext.ModuleName()))
            .ToArray();

        if (functions.Length == 0)
        {
            _buildState.Add(LogRepo.UnknownVariableOrFunction, $"Could not find variable or function named '{_functionName}'");
            return new NoCodeGen(context.Primitives.Unknown);
        }

        if (functions.Length > 1)
        {
            _buildState.Add(
                LogRepo.AmbiguousFunction,
                $"Ambigious function referenced: '{_functionName}'. Found {functions.Length} matches.");
            return new NoCodeGen(context.Primitives.Unknown);
        }

        if (functions[0].ExternSource != ExternSource.Raptor && functions[0].ExternSource != ExternSource.None)
        {
            _buildState.Add(LogRepo.InvalidFunctionPointer, "Can not use an extern function as a function pointer.");
            return new NoCodeGen(context.Primitives.Unknown);
        }

        Function func = functions[0];

        if(func.Unsafe && !context.UnsafeFlag.HasFlag(UnsafeFlag.CallUnsafe))
        {
            _buildState.Add(
                LogRepo.UseUnsafeFunctionOutsideUnsafe,
                $"Can not use '{func.Name}' outside of an unsafe block, as the function is marked as unsafe.");
        }

        return new FunctionLookupCodeGen(func);
    }

    public TypeRef Type(AnalysisContext context)
    {
        Function[] functions = context.ModuleContext.GetFunctions(_functionName);
        if (functions.Length != 1)
        {
            return context.Primitives.Unknown;
        }

        return functions[0].Type.PointerType();
    }
}

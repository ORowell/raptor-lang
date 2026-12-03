using Raptor.Compilation.Ast.Abstractions;
using Raptor.Compilation.BuildLogging;
using Raptor.Compilation.CodeGen;
using Raptor.Compilation.LlvmWrappers;
using Raptor.Compilation.Modules;
using Raptor.Compilation.Parsing;
using Raptor.Compilation.Variables;

namespace Raptor.Compilation.Ast;

public class CallExpr : IExpr
{
    private readonly string? _funcName;

    private readonly IExpr[] _args;
    private readonly NamedFunctionArgumentDescription[] _namedArgs;

    private readonly BuildState _buildState;

    private readonly GenericArgumentDescription[]? _genericArgs;

    private readonly IExpr? _providedFuncPtr;

    public CallExpr(
        string funcName,
        IExpr[] args,
        NamedFunctionArgumentDescription[] namedArgs,
        BuildState buildState,
        GenericArgumentDescription[]? genericArgs)
    {
        _funcName = funcName;
        _providedFuncPtr = null;

        _args = args;
        _namedArgs = namedArgs;
        _buildState = buildState;

        _genericArgs = genericArgs;
    }

    public CallExpr(IExpr funcPtr, IExpr[] args, BuildState buildState)
    {
        _funcName = null;
        _providedFuncPtr = funcPtr;

        _args = args;
        _namedArgs = [];
        _buildState = buildState;

        _genericArgs = null;
    }

    public ICodeGen Analyse(AnalysisContext context, bool forStore)
    {
        return Analyse(context, null);
    }

    // Operator overloading does not analyse arguments in CallExpr, as they've already been analysed beforehand
    public ICodeGen Analyse(AnalysisContext context, ICodeGen[]? analysedArgs)
    {
        TypeRef returnType = context.Primitives.Void;

        (TypeRef[] actualArgs, ICodeGen[] argCodeGens) = AnalyseArgs(context, analysedArgs);
        List<NamedFunctionArgument> namedArgs = AnalyseNamedArgs(context);

        IExpr? funcPtrExpr = _providedFuncPtr;
        if (_funcName != null && context.VarInfos.Contains(_funcName))
        {
            funcPtrExpr = new IdentifierLookupExpr(_funcName, _buildState);
        }

        TypeRef[] expectedArgs;
        string name;
        bool @unsafe;
        ICodeGen? funcPtr = null;
        Function? func = null;
        ExternSource externSource;
        NamedFunctionArgumentValue[] namedArgValues;

        if (funcPtrExpr == null && _funcName != null)
        {
            string funcName = _funcName;
            if (_funcName == "len" && actualArgs.Length == 1 && actualArgs[0].DereferenceType()?.IsSlice() == true)
            {
                funcName = BaseModule.SliceLengthFuncName;
                actualArgs[0] = context.ModuleContext.I8.SliceType().PointerType();
            }
            else if (_funcName == "SliceFromPointer" && actualArgs.Length == 2 && actualArgs[0].IsPointer() && actualArgs[1] == context.ModuleContext.I32)
            {
                funcName = BaseModule.SliceFromPtrFuncName;
                actualArgs[0] = context.ModuleContext.I8.PointerType();
            }

            GenericArgument[]? genericArgs = _genericArgs?
                .Select(x => new GenericArgument(x.TypeDescription.ToType(context.ModuleContext, context.GenericLookup)))
                .ToArray();

            FunctionLookupResult lookupResult = context.ModuleContext.GetFunction(
                funcName,
                actualArgs,
                namedArgs.Select(x => new NamedFunctionArgumentTyped(x.Name, x.Value.Type(context))).ToArray(),
                genericArgs,
                context.GenericLookup.SourcePackage,
                false);

            if (lookupResult.Result == FunctionLookupResultType.NoMatch)
            {
                _buildState.Add(LogRepo.UnknownFunction, $"Unknown function '{funcName}'.");
                return new NoCodeGen(context.Primitives.Unknown);
            }

            if (lookupResult.Result == FunctionLookupResultType.Ambiguous)
            {
                _buildState.Add(LogRepo.AmbiguousFunctionOrVariable, $"Ambiguous function call to '{funcName}'.");
                return new NoCodeGen(context.Primitives.Unknown);
            }

            if (lookupResult.Result == FunctionLookupResultType.IncorrectArgs)
            {
                _buildState.Add(
                    LogRepo.InvalidArguments,
                    $"Invalid arguments passed to function '{funcName}'. Found ({string.Join(", ", actualArgs.Select(a => a.DisplayString()).Concat(namedArgs.Select(b => $"{b.Name}: {b.Value.Type(context).DisplayString()}")))})");
                return new NoCodeGen(context.Primitives.Unknown);
            }

            func = lookupResult.ExtractFunction();

            var namedArgValuesList = new List<NamedFunctionArgumentValue>();
            foreach (var optionalArg in func.OptionalArgs)
            {
                NamedFunctionArgument? namedArg = namedArgs.FirstOrDefault(x => x.Name == optionalArg.Name);
                if (namedArg != null)
                {
                    ICodeGen value = namedArg.Value;
                    namedArgValuesList.Add(value);
                }
                else
                {
                    AnalysedOptionalParameterType value = optionalArg.GetDefaultValue(context, _buildState);
                    NamedFunctionArgumentValue toAdd = value switch
                    {
                        CompTimeValue compTimeValue => compTimeValue,
                        string contextAccessField => GetContextAccessDefaultParameter(context, contextAccessField)
                    };
                    namedArgValuesList.Add(toAdd);
                }
            }

            externSource = func.ExternSource;
            returnType = func.ReturnType;
            expectedArgs = func.Args.Select(x => x.Type).ToArray();
            name = func.Name;
            @unsafe = func.Unsafe;
            namedArgValues = namedArgValuesList.ToArray();
        }
        else if (funcPtrExpr != null)
        {
            funcPtr = funcPtrExpr.Analyse(context, false);
            TypeRef type = funcPtr.Type(context);
            TypeFunctionDetails? funcDetails = type.TryGetFunctionDetails();

            if (funcDetails == null)
            {
                _buildState.Add(LogRepo.InvalidFunctionPointer, "Expression to call was not a function.");
                return new NoCodeGen(context.Primitives.Unknown);
            }

            if (_namedArgs.Length > 0)
            {
                _buildState.Add(LogRepo.InvalidArguments, "Cannot use named arguments with function pointers.");
            }

            externSource = ExternSource.None;
            returnType = funcDetails.ReturnType;
            expectedArgs = funcDetails.Args;
            name = type.DisplayString();
            @unsafe = false;    // Checking whether it's unsafe is done during the func ptr lookup
            namedArgValues = [];
        }
        else
        {
            throw new CompilerException("Neither function name nor function pointer was set in call expression.");
        }

        if (externSource == ExternSource.None || externSource == ExternSource.Raptor)
        {
            actualArgs = [context.ModuleContext.MutContextPtr(), .. actualArgs];
        }

        bool isVarargs = func != null && func.IsVarargs;
        bool isExternVarargs = isVarargs && externSource == ExternSource.C;
        bool isNonExternVarargs = isVarargs && !isExternVarargs;

        string? variableName = AddReturnVariable(context, returnType, argCodeGens, funcPtr, func);

        bool argsValid = ValidateArgs(actualArgs, expectedArgs, name, isExternVarargs, isNonExternVarargs);
        if (!argsValid)
        {
            return new NoCodeGen(context.Primitives.Unknown);
        }

        if (!context.UnsafeFlag.HasFlag(UnsafeFlag.CallUnsafe) && (@unsafe || (context.UnsafeExtern && func?.ExternSource == ExternSource.C)))
        {
            _buildState.Add(LogRepo.UseUnsafeFunctionOutsideUnsafe, $"Can not call '{name}' outside of an unsafe block or function.");
        }

        return new CallCodeGen(func, argCodeGens, namedArgValues, funcPtr, variableName, returnType, externSource, _buildState);
    }

    private ICodeGen GetContextAccessDefaultParameter(AnalysisContext context, string contextAccessField)
    {
        TypeRef contextPtrType = context.ModuleContext.BaseModule().MutContextPtr();
        TypeRef contextType = contextPtrType.DereferenceType() ?? throw new CompilerException("Context pointer isn't a pointer");

        return new StructAccessCodeGen(
            new VariableCodeGen("context", contextPtrType, _buildState),
            contextAccessField,
            contextPtrType,
            _buildState);
    }

    private string? AddReturnVariable(
        AnalysisContext context,
        TypeRef returnType,
        ICodeGen[] argCodeGens,
        ICodeGen? funcPtr,
        Function? func)
    {
        if (returnType == context.Primitives.Void)
        {
            return null;
        }

        TypeRef type = Type(context, argCodeGens, funcPtr, func);

        string variableName = $"callResult {Guid.NewGuid()}";

        context.VarInfos.Add(
            variableName,
            new VariableInfo(variableName, type, context.ModuleContext.ModuleName(), context.ModuleRegistry, context.UnsafeFlag)
                .MarkInitialised(),
            _buildState);

        return variableName;
    }

    private bool ValidateArgs(
        TypeRef[] actualArgs,
        TypeRef[] expectedArgs,
        string name,
        bool isExternVarargs,
        bool isNonExternVarargs)
    {
        if (isNonExternVarargs)
        {
            int fixedArgCount = expectedArgs.Length - 1;
            if (actualArgs.Length < fixedArgCount)
            {
                _buildState.Add(
                    LogRepo.InvalidArguments,
                    $"Expected at least {fixedArgCount} arguments in call to '{name}' but found {_args.Length}.");
                return false;
            }

            ValidateArgTypes(expectedArgs, actualArgs, fixedArgCount, name);

            TypeRef sliceType = expectedArgs[expectedArgs.Length - 1];
            TypeRef? elementType = sliceType.DereferenceType();
            if (elementType != null)
            {
                for (int i = fixedArgCount; i < actualArgs.Length; i++)
                {
                    if (!actualArgs[i].ValidateMatches(elementType, false))
                    {
                        _buildState.Add(
                            LogRepo.InvalidArguments,
                            $"Invalid variadic argument passed to '{name}' - expected {elementType.DisplayString()} but found {actualArgs[i].DisplayString()}.");
                    }
                }
            }

            return true;
        }
        
        if (isExternVarargs)
        {
            if (actualArgs.Length < expectedArgs.Length)
            {
                _buildState.Add(
                    LogRepo.InvalidArguments,
                    $"Expected at least {expectedArgs.Length} arguments in call to '{name}' but found {_args.Length}.");
                return false;
            }

            ValidateArgTypes(expectedArgs, actualArgs, expectedArgs.Length, name);
            return true;
        }

        if (expectedArgs.Length != actualArgs.Length)
        {
            _buildState.Add(
                LogRepo.InvalidArguments,
                $"Expected {expectedArgs.Length} arguments in call to '{name}' but found {_args.Length}.");
            return false;
        }

        ValidateArgTypes(expectedArgs, actualArgs, actualArgs.Length, name);
        return true;
    }

    private List<NamedFunctionArgument> AnalyseNamedArgs(AnalysisContext context)
    {
        var namedArgs = new List<NamedFunctionArgument>();
        foreach (var namedArg in _namedArgs)
        {
            if (namedArgs.Any(x => x.Name == namedArg.Name))
            {
                _buildState.Add(LogRepo.InvalidArguments, $"Duplicate named argument '{namedArg.Name}'.");
            }

            ICodeGen namedArgCodeGen = namedArg.Value.Analyse(context, false);
            namedArgs.Add(new NamedFunctionArgument(namedArg.Name, namedArgCodeGen));
        }

        return namedArgs;
    }

    private (TypeRef[] actualArgs, ICodeGen[] argCodeGens) AnalyseArgs(AnalysisContext context, ICodeGen[]? analysedArgs)
    {
        var actualArgs = new TypeRef[_args.Length];
        var argCodeGens = analysedArgs ?? new ICodeGen[_args.Length];

        for (int i = 0; i < actualArgs.Length; i++)
        {
            if (analysedArgs == null)
            {
                argCodeGens[i] = _args[i].Analyse(context, false);
                actualArgs[i] = argCodeGens[i].Type(context);
            }
            else
            {
                actualArgs[i] = analysedArgs[i].Type(context);
            }
        }

        return (actualArgs, argCodeGens);
    }

    private void ValidateArgTypes(TypeRef[] expectedArgs, TypeRef[] actualArgs, int count, string name)
    {
        for (int i = 0; i < count; i++)
        {
            TypeRef expectedType = expectedArgs[i];
            TypeRef actualType = actualArgs[i];
            if (!actualType.ValidateMatches(expectedType, false))
            {
                _buildState.Add(
                    LogRepo.InvalidArguments,
                    $"Invalid argument passed to '{name}' - expected {expectedType.DisplayString()} but found {actualType.DisplayString()}.");
            }
        }
    }

    private static TypeRef Type(AnalysisContext context, ICodeGen[] args, ICodeGen? funcPtr, Function? func)
    {
        if(func != null)
        {
            if(func.Name == BaseModule.SliceFromPtrFuncName)
            {
                TypeRef derefType = args[0].Type(context).DereferenceType()
                    ?? throw new CompilerException("SliceFromPointer expects pointer.");
                return derefType.SliceType();
            }

            return func.ReturnType;
        }

        if(funcPtr != null)
        {
            TypeRef type = funcPtr.Type(context);
            TypeFunctionDetails funcDetails = type.GetFunctionDetails();
            return funcDetails.ReturnType;
        }

        return context.Primitives.Unknown;
    }
}

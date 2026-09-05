namespace Raptor.Compilation.Modules;

public class FunctionLookupResult
{
    private readonly IFunction? _func;

    public FunctionLookupResult(IFunction? func, FunctionLookupResultType type)
    {
        _func = func;
        Result = type;
    }

    public FunctionLookupResultType Result { get; }

    public Function ExtractFunction()
    {
        if(_func == null)
        {
            throw new CompilerException($"Can not extract function lookup result of type {Result}.");
        }

        if(_func is Function function)
        {
            return function;
        }

        throw new CompilerException("Generic function was not generated correctly.");
    }

    public IFunction? TryExtractFunction()
    {
        return _func;
    }

    public FunctionLookupResult? GenerateIfNecessary(GenericArgument[]? genericArgs, ModuleContext moduleContext)
    {
        if(_func == null)
        {
            throw new CompilerException($"Can not generate function lookup result of type {Result}.");
        }

        if(_func is Function function)
        {
            return this;
        }

        if(_func is GenericFunction genericFunc)
        {
            if(genericArgs == null)
            {
                throw new CompilerException("Generic arguments were null when generating generic function.");
            }

            string mangledName = NameMangler.MangleGeneric(genericFunc.Name, genericArgs);

            bool valid = genericFunc.Generate(mangledName, genericArgs, moduleContext);

            if (!valid)
            {
                return NoMatch();
            }

            // Go round again, and this time it should fine the function that was just generated
            return null;
        }

        throw new CompilerException($"Unknown function type: {_func.GetType().Name}.");
    }

    public static FunctionLookupResult StrongMatch(IFunction func)
    {
        return new FunctionLookupResult(
            func,
            FunctionLookupResultType.StrongMatch);
    }

    public static FunctionLookupResult WeakMatch(IFunction func)
    {
        return new FunctionLookupResult(func, FunctionLookupResultType.WeakMatch);
    }

    public static FunctionLookupResult IncorrectArgs(IFunction func)
    {
        return new FunctionLookupResult(func, FunctionLookupResultType.IncorrectArgs);
    }

    public static FunctionLookupResult Ambiguous(IFunction func)
    {
        return new FunctionLookupResult(func, FunctionLookupResultType.Ambiguous);
    }

    public static FunctionLookupResult NoMatch()
    {
        return new FunctionLookupResult(null, FunctionLookupResultType.NoMatch);
    }
}

public enum FunctionLookupResultType
{
    StrongMatch = 0,
    WeakMatch = 1,
    IncorrectArgs = 2,
    NoMatch = 3,
    Ambiguous = 4,
}

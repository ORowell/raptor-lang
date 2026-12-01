using Raptor.Compilation.LlvmWrappers;

namespace Raptor.Compilation.Modules;

public static class FunctionSelection
{
    // TODO: use namedArgs
    public static FunctionLookupResult SelectFunctionOverload(
        IFunction[] candidates,
        TypeRef[] providedArgs,
        NamedFunctionArgumentTyped[] namedArgs,
        ModuleContext moduleContext,
        GenericArgument[]? genericArgs)
    {
        if(candidates.Length == 0)
        {
            return FunctionLookupResult.NoMatch();
        }

        var strongMatches = new List<IFunction>();
        var weakMatches = new List<IFunction>();

        bool anyMatches = false;
        foreach (IFunction candidate in candidates)
        {
            anyMatches = true;

            MatchStrength matchStrength = GetMatchStrength(candidate, providedArgs, namedArgs, genericArgs, moduleContext);
            if(matchStrength == MatchStrength.None)
            {
                continue;
            }

            if(matchStrength == MatchStrength.Weak)
            {
                weakMatches.Add(candidate);
                continue;
            }

            strongMatches.Add(candidate);
        }

        if(!anyMatches)
        {
            return FunctionLookupResult.NoMatch();
        }

        if(strongMatches.Count == 1)
        {
            return FunctionLookupResult.StrongMatch(strongMatches[0]);
        }

        if(strongMatches.Count > 1)
        {
            IEnumerable<IFunction> withoutGenerics = strongMatches.Where(x => x is not GenericFunction);

            if(withoutGenerics.Count() == 1)
            {
                return FunctionLookupResult.StrongMatch(withoutGenerics.First());
            }

            return FunctionLookupResult.Ambiguous(strongMatches[0]);
        }

        if(weakMatches.Count == 1)
        {
            return FunctionLookupResult.WeakMatch(weakMatches[0]);
        }

        if (weakMatches.Count > 1)
        {
            IEnumerable<IFunction> withoutGenerics = weakMatches.Where(x => x is not GenericFunction);

            if (withoutGenerics.Count() == 1)
            {
                return FunctionLookupResult.WeakMatch(withoutGenerics.First());
            }

            return FunctionLookupResult.Ambiguous(weakMatches[0]);
        }

        return FunctionLookupResult.IncorrectArgs(candidates[0]);
    }

    private static MatchStrength GetMatchStrength(
        IFunction candidate,
        TypeRef[] args,
        NamedFunctionArgumentTyped[] namedArgs,
        GenericArgument[]? genericArgs,
        ModuleContext moduleContext)
    {
        FunctionArgument[]? candidateArgs = candidate.Args(moduleContext, genericArgs);
        OptionalFunctionArgument[]? candidateOptionalArgs = candidate.OptionalArgs(moduleContext, genericArgs);
        if (candidateArgs == null || candidateOptionalArgs == null)
        {
            return MatchStrength.None;
        }

        bool isVarargs = candidate.IsVarargs;
        bool isExternVarargs = isVarargs && candidate.ExternSource == ExternSource.C;
        bool isNonExternVarargs = isVarargs && !isExternVarargs;

        if (!isVarargs && args.Length != candidateArgs.Length)
        {
            return MatchStrength.None;
        }

        if (isExternVarargs && args.Length < candidateArgs.Length)
        {
            return MatchStrength.None;
        }

        if (isNonExternVarargs && args.Length < candidateArgs.Length - 1)
        {
            return MatchStrength.None;
        }

        bool weakMatch = false;

        int fixedArgCount;
        if (isNonExternVarargs)
        {
            fixedArgCount = candidateArgs.Length - 1;
        }
        else if (isExternVarargs)
        {
            fixedArgCount = candidateArgs.Length;
        }
        else
        {
            fixedArgCount = args.Length;
        }

        for (int i = 0; i < fixedArgCount; i++)
        {
            if (!CheckArgMatch(args[i], candidateArgs[i].Type, ref weakMatch))
            {
                return MatchStrength.None;
            }
        }

        if (isNonExternVarargs && candidateArgs.Length > 0)
        {
            TypeRef? elementType = candidateArgs[candidateArgs.Length - 1].Type.DereferenceType();
            if (elementType != null)
            {
                for (int i = fixedArgCount; i < args.Length; i++)
                {
                    if (!CheckArgMatch(args[i], elementType, ref weakMatch))
                    {
                        return MatchStrength.None;
                    }
                }
            }
        }

        foreach(NamedFunctionArgumentTyped namedArg in namedArgs)
        {
            OptionalFunctionArgument? candidateArg = candidateOptionalArgs.FirstOrDefault(x => x.Name == namedArg.Name);
            if (candidateArg == null)
            {
                return MatchStrength.None;
            }

            if(!CheckArgMatch(namedArg.Type, candidateArg.Type, ref weakMatch))
            {
                return MatchStrength.None;
            }
        }

        return weakMatch ? MatchStrength.Weak : MatchStrength.Strong;
    }

    private static bool CheckArgMatch(TypeRef actual, TypeRef expected, ref bool weakMatch)
    {
        if (!actual.ValidateMatches(expected, false))
        {
            return false;
        }

        if (!actual.ValidateMatches(expected, true))
        {
            weakMatch = true;
        }

        return true;
    }
}

public enum MatchStrength
{
    Strong = 0,
    Weak = 1,
    None = 2,
    Ambiguous = 3,
}

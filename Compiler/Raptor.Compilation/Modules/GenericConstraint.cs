using Raptor.Compilation.Ast.Abstractions;
using Raptor.Compilation.BuildLogging;
using Raptor.Compilation.Lexing;
using Raptor.Compilation.LlvmWrappers;
using Raptor.Compilation.Parsing;
using System.Data;

namespace Raptor.Compilation.Modules;

public class GenericConstraint
{
    private readonly GenericArgumentDescription[] _genericArgs;

    private GenericConstraint(
        GenericConstraintType constraintType,
        GenericArgumentDescription[] genericArgs,
        string? customConstraintName)
    {
        ConstraintType = constraintType;
        _genericArgs = genericArgs;
        CustomConstraintName = customConstraintName;
    }

    public GenericConstraintType ConstraintType { get; }

    public string? CustomConstraintName { get; }

    public Function[] GetProviders(
        ModuleContext callingModuleContext,
        GenericLookup genericLookup,
        BuildState buildState)
    {
        string sourcePackage = genericLookup.SourcePackage;

        if (genericLookup.ForDuplicateGenericFunctionCheck)
        {
            // Don't need to get providers for duplicate generic function checks
            return Array.Empty<Function>();
        }

        switch (ConstraintType)
        {
            case GenericConstraintType.Custom:
                return GetCustomProviders(callingModuleContext, buildState, genericLookup);
            case GenericConstraintType.Comparison:
                var comparisonProvider = GetComparisonProvider(callingModuleContext, buildState, genericLookup, sourcePackage);
                return comparisonProvider != null ? [comparisonProvider] : Array.Empty<Function>();
            case GenericConstraintType.Addition:
                var additionProvider = GetMultiArgOperatorOverloadProvider(
                    buildState,
                    callingModuleContext,
                    genericLookup,
                    false,
                    $"operator{(int)'+'}",
                    "addition",
                    sourcePackage);
                return additionProvider != null ? [additionProvider] : Array.Empty<Function>();
            case GenericConstraintType.Subtraction:
                var subtractionProvider = GetMultiArgOperatorOverloadProvider(
                    buildState,
                    callingModuleContext,
                    genericLookup,
                    false,
                    $"operator{(int)'-'}",
                    "subtraction",
                    sourcePackage);
                return subtractionProvider != null ? [subtractionProvider] : Array.Empty<Function>();
            case GenericConstraintType.Multiplication:
                var multiplicationProvider = GetMultiArgOperatorOverloadProvider(
                    buildState,
                    callingModuleContext,
                    genericLookup,
                    false,
                    $"operator{(int)'*'}",
                    "multiplication",
                    sourcePackage);
                return multiplicationProvider != null ? [multiplicationProvider] : Array.Empty<Function>();
            case GenericConstraintType.Division:
                var divisionProvider = GetMultiArgOperatorOverloadProvider(
                    buildState,
                    callingModuleContext,
                    genericLookup,
                    false,
                    $"operator{(int)'/'}",
                    "division",
                    sourcePackage);
                return divisionProvider != null ? [divisionProvider] : Array.Empty<Function>();

            case GenericConstraintType.Index:
                var indexProvider = GetMultiArgOperatorOverloadProvider(
                    buildState,
                    callingModuleContext,
                    genericLookup,
                    true,
                    $"operator{Tokens.EmptyIndex}",
                    "index",
                    sourcePackage);
                return indexProvider != null ? [indexProvider] : Array.Empty<Function>();
            default:
                throw new NotImplementedException($"Unknown generic constraint type: {ConstraintType}.");
        }
    }

    private Function? GetMultiArgOperatorOverloadProvider(
        BuildState buildState,
        ModuleContext moduleContext,
        GenericLookup overallGenericLookup,
        bool isIndex,
        string funcName,
        string constraintName,
        string sourcePackage)
    {
        TypeRef param1 = _genericArgs[0].TypeDescription.ToType(moduleContext, overallGenericLookup);
        TypeRef param2 = _genericArgs[1].TypeDescription.ToType(moduleContext, overallGenericLookup);
        TypeRef result = _genericArgs[2].TypeDescription.ToType(moduleContext, overallGenericLookup);

        if (param1.IsPointer() || (!isIndex && (param2.IsPointer() || result.IsPointer())))
        {
            buildState.Add(
                LogRepo.InvalidGenericArgument,
                $"Operator overloads constraints arguments should not be pointers. Found: {param1}, {param2}, {result}.");
            return null;
        }

        // First arg of operator overload must be the containing type
        if (!isIndex && (param1.IsInt() || param1.IsFloat()))
        {
            if (param1 != param2 || param1 != result)
            {
                buildState.Add(
                    LogRepo.InvalidGenericArgument,
                    $"Operator overloads for primitive types must have all arguments of the same type. Found: {param1.DisplayString()}, {param2.DisplayString()}, {result.DisplayString()}.");
                return null;
            }

            // Primitives don't need functions for this
            return null;
        }

        GenericArgument[] genericArgs = _genericArgs
            .Select(x => x.ToGenericArgument(moduleContext, overallGenericLookup))
            .ToArray();

        ConstraintFunction constraintFunction = isIndex
            ? IndexConstraintFunction(buildState)
            : MultiArgOperatorOverloadConstraintFunction(buildState, funcName);

        Function[] results = CustomConstraint.GetFunctions(
            moduleContext,
            genericArgs,
            buildState,
            ["T1", "T2", "R"],
            [constraintFunction],
            constraintName,
            sourcePackage);

        return results.Length > 0 ? results[0] : null;
    }

    private Function? GetComparisonProvider(
        ModuleContext callingModuleContext,
        BuildState buildState,
        GenericLookup genericLookup,
        string sourcePackage)
    {
        TypeRef param1 = _genericArgs[0].TypeDescription.ToType(callingModuleContext, genericLookup);

        if (param1.IsPointer())
        {
            buildState.Add(
                LogRepo.InvalidGenericArgument,
                $"Operator overloads constraints arguments should not be pointers. Found: {param1}.");
            return null;
        }

        // First arg of operator overload must be the containing type
        if (param1.IsInt() || param1.IsFloat() || param1 == callingModuleContext.ModuleRegistry.Primitives.Bool)
        {
            // Primitives don't need functions for this
            return null;
        }

        GenericArgument[] genericArgs = _genericArgs
            .Select(x => x.ToGenericArgument(callingModuleContext, genericLookup))
            .ToArray();

        ConstraintFunction constraintFunction = ComparisonConstraintFunction(buildState);

        var functions = CustomConstraint.GetFunctions(
            callingModuleContext,
            genericArgs,
            buildState,
            ["T"],
            [constraintFunction],
            "comparison",
            sourcePackage);

        return functions.Length > 0 ? functions[0] : null;
    }

    private Function[] GetCustomProviders(
        ModuleContext callingModuleContext,
        BuildState buildState,
        GenericLookup overallGenericLookup)
    {
        if (CustomConstraintName == null)
        {
            throw new CompilerException("Custom constraint is missing required data.");
        }

        CustomConstraint? constraint = callingModuleContext.GetConstraint(CustomConstraintName, buildState, overallGenericLookup.SourcePackage);
        if (constraint == null)
        {
            // Logging handled in the method
            return [];
        }

        GenericArgument[] newGenericArgs = _genericArgs
            .Select(x => x.ToGenericArgument(callingModuleContext, overallGenericLookup))
            .ToArray();

        return constraint.GetFunctions(callingModuleContext, newGenericArgs, buildState);
    }

    public void RegisterRequiredAnalysisFunctions(
        ModuleContext moduleContext,
        BuildState buildState,
        GenericLookup overallGenericLookup,
        string sourcePackage)
    {
        switch (ConstraintType)
        {
            case GenericConstraintType.Custom:
                RegisterRequiredAnalysisFunctionsCustom(moduleContext, buildState, overallGenericLookup, sourcePackage);
                break;

            case GenericConstraintType.Addition:
                RegisterMultiArgOperatorOverloadFunction(
                    moduleContext,
                    buildState,
                    overallGenericLookup,
                    $"operator{(int)'+'}",
                    "addition",
                    sourcePackage);
                break;

            case GenericConstraintType.Subtraction:
                RegisterMultiArgOperatorOverloadFunction(
                    moduleContext,
                    buildState,
                    overallGenericLookup,
                    $"operator{(int)'-'}",
                    "subtraction",
                    sourcePackage);
                break;

            case GenericConstraintType.Multiplication:
                RegisterMultiArgOperatorOverloadFunction(
                    moduleContext,
                    buildState,
                    overallGenericLookup,
                    $"operator{(int)'*'}",
                    "multiplication",
                    sourcePackage);
                break;

            case GenericConstraintType.Division:
                RegisterMultiArgOperatorOverloadFunction(
                    moduleContext,
                    buildState,
                    overallGenericLookup,
                    $"operator{(int)'/'}",
                    "division",
                    sourcePackage);
                break;

            case GenericConstraintType.Comparison:
                RegisterComparisonOverloadFunction(moduleContext, buildState, overallGenericLookup, sourcePackage);
                break;

            case GenericConstraintType.Index:
                RegisterIndexFunction(moduleContext, buildState, overallGenericLookup, sourcePackage);
                break;

            default:
                throw new CompilerException($"Unknown generic constraint type: {ConstraintType}.");

        }
    }

    private void RegisterMultiArgOperatorOverloadFunction(
        ModuleContext moduleContext,
        BuildState buildState,
        GenericLookup overallGenericLookup,
        string funcName,
        string constraintName,
        string sourcePackage)
    {
        RegisterRequiredAnalysisFunctionsCustom(
            moduleContext,
            buildState,
            overallGenericLookup,
            ["T1", "T2", "R"],
            [MultiArgOperatorOverloadConstraintFunction(buildState, funcName)],
            constraintName,
            sourcePackage);
    }

    private void RegisterComparisonOverloadFunction(
        ModuleContext moduleContext,
        BuildState buildState,
        GenericLookup overallGenericLookup,
        string sourcePackage)
    {
        RegisterRequiredAnalysisFunctionsCustom(
            moduleContext,
            buildState,
            overallGenericLookup,
            ["T"],
            [ComparisonConstraintFunction(buildState)],
            "comparison",
            sourcePackage);
    }

    private void RegisterIndexFunction(
        ModuleContext moduleContext,
        BuildState buildState,
        GenericLookup overallGenericLookup,
        string sourcePackage)
    {
        RegisterRequiredAnalysisFunctionsCustom(
            moduleContext,
            buildState,
            overallGenericLookup,
            ["T1", "T2", "R"],
            [IndexConstraintFunction(buildState)],
            "index",
            sourcePackage);
    }

    private void RegisterRequiredAnalysisFunctionsCustom(
        ModuleContext moduleContext,
        BuildState buildState,
        GenericLookup overallGenericLookup,
        string sourcePackage)
    {
        if(CustomConstraintName == null)
        {
            throw new CompilerException("No custom constraint name was provided.");
        }

        CustomConstraint? constraint = moduleContext.GetConstraint(CustomConstraintName, buildState, overallGenericLookup.SourcePackage);
        if(constraint == null)
        {
            // Logging handled in the above method
            return;
        }

        RegisterRequiredAnalysisFunctionsCustom(
            moduleContext,
            buildState,
            overallGenericLookup,
            constraint.GenericTypeNames,
            constraint.Functions,
            CustomConstraintName,
            sourcePackage);
    }

    private void RegisterRequiredAnalysisFunctionsCustom(
        ModuleContext moduleContext,
        BuildState buildState,
        GenericLookup overallGenericLookup,
        string[] genericTypeNames,
        ConstraintFunction[] functions,
        string constraintName,
        string sourcePackage)
    {
        if (genericTypeNames.Length != _genericArgs.Length)
        {
            buildState.Add(
                LogRepo.InvalidGenericArgument,
                $"Constraint {constraintName} expects {genericTypeNames.Length} generic arguments, but got {_genericArgs.Length}.");
            return;
        }

        GenericLookup constraintGenericLookup = GenericHelper.CreateGenericLookup(
            _genericArgs
                .Select(x => x.ToGenericArgument(moduleContext, overallGenericLookup))
                .ToArray(),
            genericTypeNames,
            sourcePackage);

        bool containsGenericAnalysisType = false;
        foreach (TypeRef type in constraintGenericLookup.Values)
        {
            Struct? s = moduleContext.GetStruct(type.BaseType());
            if (s == null)
            {
                continue;
            }

            if (s.GeneratedGenericAnalysisType)
            {
                containsGenericAnalysisType = true;
                break;
            }
        }

        if (!containsGenericAnalysisType)
        {
            buildState.Add(
                LogRepo.ConstraintWithoutGenericParameters,
                "Generic constraints must have at least one generic type as a parameter.");
            return;
        }

        foreach (ConstraintFunction func in functions)
        {
            RegisterFunctionIfDoesNotExist(
                func.Name,
                func.ReturnType.ToType(moduleContext, constraintGenericLookup),
                func.Args.Select(x => x.ToFunctionArgument(moduleContext, constraintGenericLookup)).ToArray(),
                [],
                moduleContext,
                buildState,
                sourcePackage);
        }
    }

    private void RegisterFunctionIfDoesNotExist(
        string name,
        TypeRef returnType,
        FunctionArgument[] args,
        OptionalFunctionArgument[] optionalArgs,
        ModuleContext moduleContext,
        BuildState buildState,
        string sourcePackage)
    {
        moduleContext.RegisterFunction(
            name,
            returnType,
            args,
            optionalArgs,
            ExternSource.None,
            buildState,
            AccessModifier.Public,
            false,
            false,
            false,
            true,
            sourcePackage);
    }

    public static GenericConstraint Addition(
        GenericArgumentDescription param1,
        GenericArgumentDescription param2,
        GenericArgumentDescription result)
    {
        return new GenericConstraint(GenericConstraintType.Addition, [param1, param2, result], null);
    }

    public static GenericConstraint Subtraction(
        GenericArgumentDescription param1,
        GenericArgumentDescription param2,
        GenericArgumentDescription result)
    {
        return new GenericConstraint(GenericConstraintType.Subtraction, [param1, param2, result], null);
    }

    public static GenericConstraint Multiplication(
        GenericArgumentDescription param1,
        GenericArgumentDescription param2,
        GenericArgumentDescription result)
    {
        return new GenericConstraint(GenericConstraintType.Multiplication, [param1, param2, result], null);
    }

    public static GenericConstraint Division(
        GenericArgumentDescription param1,
        GenericArgumentDescription param2,
        GenericArgumentDescription result)
    {
        return new GenericConstraint(GenericConstraintType.Division, [param1, param2, result], null);
    }

    public static GenericConstraint Comparison(GenericArgumentDescription type)
    {
        return new GenericConstraint(GenericConstraintType.Comparison, [type], null);
    }

    public static GenericConstraint Index(
        GenericArgumentDescription param1,
        GenericArgumentDescription param2,
        GenericArgumentDescription result)
    {
        return new GenericConstraint(GenericConstraintType.Index, [param1, param2, result], null);
    }

    public static GenericConstraint Custom(
        string customConstraintName,
        GenericArgumentDescription[] genericArgs)
    {
        return new GenericConstraint(GenericConstraintType.Custom, genericArgs, customConstraintName);
    }

    private static ConstraintFunction MultiArgOperatorOverloadConstraintFunction(
        BuildState buildState,
        string funcName)
    {
        return new ConstraintFunction(
            funcName,
            new TypeDescription("R", buildState),
            [
                Internals.ContextFunctionArgumentDescription(buildState),
                new FunctionArgumentDescription("param1", new TypeDescription("T1", buildState, true), false),
                new FunctionArgumentDescription("param2", new TypeDescription("T2", buildState, true), false)
            ]);
    }

    private static ConstraintFunction ComparisonConstraintFunction(BuildState buildState)
    {
        return new ConstraintFunction(
            $"operator{Tokens.EqualsCheck}",
            new TypeDescription("bool", buildState),
            [
                Internals.ContextFunctionArgumentDescription(buildState),
                new FunctionArgumentDescription("param1", new TypeDescription("T", buildState, true), false),
                new FunctionArgumentDescription("param2", new TypeDescription("T", buildState, true), false),
            ]);
    }

    // The second argument is allowed to be a pointer for indexing
    private static ConstraintFunction IndexConstraintFunction(BuildState buildState)
    {
        return new ConstraintFunction(
            $"operator{Tokens.EmptyIndex}",
            new TypeDescription("R", buildState),
            [
                Internals.ContextFunctionArgumentDescription(buildState),
                new FunctionArgumentDescription("param1", new TypeDescription("T1", buildState, true), false),
                new FunctionArgumentDescription("param2", new TypeDescription("T2", buildState), false),
                new FunctionArgumentDescription("forStore", new TypeDescription("bool", buildState), false)
            ]);
    }
}

public enum GenericConstraintType
{
    Custom = 0,
    Addition = 1,
    Subtraction = 2,
    Multiplication = 3,
    Division = 4,
    Comparison = 5,
    Index = 6,
}

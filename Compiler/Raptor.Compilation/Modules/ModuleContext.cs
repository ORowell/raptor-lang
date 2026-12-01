using Raptor.Compilation.Ast;
using Raptor.Compilation.Ast.Abstractions;
using Raptor.Compilation.BuildLogging;
using Raptor.Compilation.Lexing;
using Raptor.Compilation.LlvmWrappers;
using Raptor.Compilation.Parsing;
using System.Data;
using System.Xml.Linq;

namespace Raptor.Compilation.Modules;

public class ModuleContext
{
    private readonly List<Module> _usings;

    private readonly Struct[] _genericArgStructs;

    public ModuleContext(
        Module module,
        ModuleRegistry moduleRegistry,
        Struct[] genericArgStructs,
        ConstraintProvider constraintProvider)
    {
        Module = module;

        _usings = new List<Module>();
        UsingNames = new HashSet<string>();

        ModuleRegistry = moduleRegistry;

        if(module.Name.Name != string.Empty)
        {
            _usings.Add(ModuleRegistry.BaseModule);
            UsingNames.Add(string.Empty);
        }

        _genericArgStructs = genericArgStructs;
        ConstraintProvider = constraintProvider;
    }

    public ModuleContext(Module module, ModuleRegistry moduleRegistry, ConstraintProvider constraintProvider)
        : this(module, moduleRegistry, new Struct[0], constraintProvider)
    { }

    public Module Module { get; }

    public HashSet<string> UsingNames { get; }

    public ModuleRegistry ModuleRegistry { get; }

    public ConstraintProvider ConstraintProvider { get; }

    public TypeRef Void => ModuleRegistry.Primitives.Void;

    public TypeRef Bool => ModuleRegistry.Primitives.Bool;

    public TypeRef I8 => ModuleRegistry.Primitives.I8;

    public TypeRef I16 => ModuleRegistry.Primitives.I16;

    public TypeRef I32 => ModuleRegistry.Primitives.I32;

    public TypeRef I64 => ModuleRegistry.Primitives.I64;

    public TypeRef F32 => ModuleRegistry.Primitives.F32;

    public TypeRef F64 => ModuleRegistry.Primitives.F64;

    public TypeRef Unknown => ModuleRegistry.Primitives.Unknown;

    public ModuleName ModuleName()
    {
        return Module.Name;
    }

    public BaseModule BaseModule() => ModuleRegistry.BaseModule;

    public TypeRef StringType() => BaseModule().GetString().Type;

    public TypeRef MutContextPtr() => BaseModule().MutContextPtr();

    public void AddUsing(Module module, BuildState buildState, bool errorForDuplicate = true)
    {
        if (UsingNames.Contains(module.Name.Name))
        {
            if (errorForDuplicate)
            {
                buildState.Add(LogRepo.DuplicateUsing, $"Reference to module '{module.Name.Name}' already declared.");
            }

            return;
        }

        _usings.Add(module);
        module.UsingLocations.Add(buildState);
        UsingNames.Add(module.Name.Name);
    }

    public GlobalVariable RegisterGlobalVariable(
        string name,
        TypeRef type,
        AccessModifier access,
        BuildState buildState,
        bool fromLibrary,
        string sourcePackage,
        IExpr init)
    {
        return Module.RegisterGlobalVariable(name, type, access, buildState, fromLibrary, sourcePackage, init);
    }

    public Function RegisterFunction(
        string name,
        TypeRef returnType,
        FunctionArgument[] args,
        OptionalFunctionArgument[] optionalArgs,
        ExternSource externSource,
        BuildState buildState,
        AccessModifier access,
        bool @unsafe,
        bool errorOnDuplicate,
        bool isVarargs,
        bool forGenericAnalysis,
        string sourcePackage)
    {
        return Module.RegisterFunction(
            name,
            returnType,
            args,
            optionalArgs,
            externSource,
            buildState,
            access,
            @unsafe,
            errorOnDuplicate,
            isVarargs,
            forGenericAnalysis,
            sourcePackage,
            ModuleRegistry);
    }

    public void RegisterGenericFunction(
        string name,
        TypeDescription returnType,
        FunctionArgumentDescription[] args,
        OptionalFunctionArgumentDescription[] optionalArgs,
        AccessModifier access,
        bool @unsafe,
        string[] genericArgDefinitions,
        GenericConstraint[] genericConstraints,
        IExpr[] body,
        BuildState buildState,
        LexerState[] lexerStates,
        ExternSource externSource,
        string sourcePackage)
    {
        Module.RegisterGenericFunction(
            name,
            returnType,
            args,
            optionalArgs,
            access,
            @unsafe,
            genericArgDefinitions,
            genericConstraints,
            body,
            buildState,
            lexerStates,
            this,
            externSource,
            sourcePackage);
    }

    public FunctionLookupResult GetFunction(
        string name,
        TypeRef[] argTypes,
        NamedFunctionArgumentTyped[] namedArgs,
        GenericArgument[]? genericArgs,
        string callingPackage,
        bool exportOverride)
    {
        var functions = new List<IFunction>();

        functions.AddRange(Module.GetFunctions(name, genericArgs));
        foreach (Module used in _usings)
        {
            IEnumerable<IFunction> functionsFromOtherModule = used
                .GetFunctions(name, genericArgs)
                .Where(x => x.Access == AccessModifier.Public || x.Access == AccessModifier.Export || Module.Name.IsWithin(x.ModuleName))
                .Where(x => exportOverride || x.Access == AccessModifier.Export
                    || (x.Access == AccessModifier.Public && x.SourcePackage == callingPackage || Module.Name.IsWithin(x.ModuleName))
                    || name == Modules.BaseModule.SliceFromPtrFuncName || name == Modules.BaseModule.SliceLengthFuncName);
            functions.AddRange(functionsFromOtherModule);
        }

        List<Function>? constraintProviders = ConstraintProvider.Get(name);
        if(constraintProviders != null)
        {
            // TODO: Think this should be fine for, but it scales badly as it runs through functions for each constraint provider function. HashSet?
            foreach (Function constraintProviderFunction in constraintProviders)
            {
                if(!functions.Any(x => x is Function func && func.MangledName == constraintProviderFunction.MangledName))
                {
                    functions.Add(constraintProviderFunction);
                }
            }
        }

        if (functions.Count == 0)
        {
            return FunctionLookupResult.NoMatch();
        }

        var filteredFunctions = new List<IFunction>();
        bool foundExtern = false;
        foreach (IFunction current in functions)
        {
            if(current.ExternSource != ExternSource.C)
            {
                filteredFunctions.Add(current);
                continue;
            }

            if(foundExtern)
            {
                continue;
            }

            foundExtern = true;
            filteredFunctions.Add(current);
        }

        FunctionLookupResult withoutContext = FunctionSelection.SelectFunctionOverload(
            functions.ToArray(),
            argTypes,
            namedArgs,
            this,
            genericArgs);

        if (withoutContext.Result == FunctionLookupResultType.StrongMatch)
        {
            return withoutContext;
        }

        FunctionLookupResult withContext = FunctionSelection.SelectFunctionOverload(
            functions.ToArray(),
            [BaseModule().MutContextPtr(), ..argTypes],
            namedArgs,
            this,
            genericArgs);

        if (withContext.Result != FunctionLookupResultType.NoMatch)
        {
            FunctionLookupResult? generateResult = withContext.GenerateIfNecessary(genericArgs, this);
            if(generateResult == null)
            {
                // Go round again now it's generated.
                var secondLookup = GetFunction(name, argTypes, namedArgs, genericArgs, callingPackage, true);
                if(secondLookup.Result == FunctionLookupResultType.NoMatch)
                {
                    return secondLookup;
                }

                if(withContext.Result == FunctionLookupResultType.Ambiguous)
                {
                    return FunctionLookupResult.Ambiguous(secondLookup.ExtractFunction());
                }

                return secondLookup;
            }

            return generateResult;
        }

        return withoutContext;
    }

    public Function[] GetFunctions(string name, string callingPackage)
    {
        var funcs = new List<IFunction>();

        funcs.AddRange(Module.GetFunctions(name, null));

        foreach(Module used in _usings)
        {
            funcs.AddRange(
                used.GetFunctions(name, null)
                    .Where(x => x.Access == AccessModifier.Export
                        || (x.Access == AccessModifier.Public && x.SourcePackage == callingPackage)
                        || name == Modules.BaseModule.SliceFromPtrFuncName || name == Modules.BaseModule.SliceLengthFuncName));
        }

        return funcs.Where(x => x is Function).Select(x => (Function)x).ToArray();
    }

    public GlobalVariable[] GetGlobalVariable(string name, string callingPackage)
    {
        var globalVariables = new List<GlobalVariable>();

        GlobalVariable? moduleGlobal = Module.GetGlobalVariable(name);
        if (moduleGlobal != null)
        {
            globalVariables.Add(moduleGlobal);
        }

        foreach (var @using in _usings)
        {
            GlobalVariable? usingGlobal = @using.GetGlobalVariable(name);
            if (usingGlobal != null
                && (usingGlobal.Access == AccessModifier.Export|| (usingGlobal.Access == AccessModifier.Public && usingGlobal.SourcePackage == callingPackage)))
            {
                globalVariables.Add(usingGlobal);
            }
        }

        return globalVariables.ToArray();
    }

    public Struct RegisterStruct(
        string name,
        TypeRef type,
        AccessModifier access,
        BuildState buildState,
        StructType structType,
        bool generatedGenericAnalysisType,
        bool canBeInitialised,
        bool fromLibrary,
        string sourcePackage,
        PartiallyGeneratedGenericType? finishGeneration)
    {
        return Module.RegisterStruct(
            name,
            type,
            access,
            buildState,
            structType,
            generatedGenericAnalysisType,
            canBeInitialised,
            fromLibrary,
            sourcePackage,
            finishGeneration);
    }

    public void RegisterGenericStruct(
        string name,
        StructFieldDescription[] fields,
        AccessModifier access,
        string[] genericArgDefinitions,
        GenericConstraint[] genericConstraints,
        FunctionExpr[] operatorOverloads,
        StructType structType,
        Dictionary<string, EnumVariantDescription> enumItems,
        BuildState buildState,
        LexerState[] lexerStates,
        bool fromLibrary,
        string sourcePackage)
    {
        Module.RegisterGenericStruct(
            name,
            fields,
            access,
            genericArgDefinitions,
            genericConstraints,
            operatorOverloads,
            structType,
            enumItems,
            buildState,
            lexerStates,
            this,
            fromLibrary,
            sourcePackage);
    }

    public void RegisterConstraint(
        string name,
        string[] genericArgDescriptions,
        AccessModifier access,
        ConstraintFunction[] functions,
        LexerState[] lexerStates,
        BuildState buildState,
        bool fromLibrary,
        string sourcePackage)
    {
        Module.RegisterConstraint(
            name,
            genericArgDescriptions,
            access,
            functions,
            lexerStates,
            buildState,
            this,
            fromLibrary,
            sourcePackage);
    }

    public void AddStructFields(string name, StructField[] structFields)
    {
        Module.AddStructFields(name, structFields);
    }

    public void AddEnumItems(string name, Dictionary<string, EnumVariant> enumItems)
    {
        Module.AddEnumItems(name, enumItems);
    }

    public Struct? GetStruct(string name, GenericArgument[]? genericArgs, BuildState buildState, string sourcePackage)
    {
        var results = new List<Struct>();
        
        Struct? s = Module.GetStruct(name, genericArgs, this);
        if(s != null)
        {
            results.Add(s);
        }

        var inaccessible = new List<Struct>();
        foreach(Module mod in _usings)
        {
            s = mod.GetStruct(name, genericArgs, this);
            if(s != null)
            {
                if (s.Access == AccessModifier.Export
                    || (s.Access == AccessModifier.Public && s.SourcePackage == sourcePackage)
                    || Module.Name.IsWithin(s.ModuleName()))
                {
                    results.Add(s);
                }
                else
                {
                    inaccessible.Add(s);
                }
            }
        }

        if (results.Count == 0)
        {
            if(inaccessible.Count > 0)
            {
                buildState.Add(
                    LogRepo.InaccessibleType,
                    $"Can not access type '{name}' as it is private in another module so can not be accessed.");

                return inaccessible.Count == 1 ? inaccessible[0] : null;
            }

            buildState.Add(LogRepo.UnknownType, $"Unknown type: '{name}'");
            return null;
        }

        if (results.Count > 1)
        {
            buildState.Add(LogRepo.AmbiguousType, $"Ambiguous type reference: '{name}'.");
        }

        return results[0];
    }

    public Struct? GetStruct(TypeRef t)
    {
        foreach(Struct genericArgType in _genericArgStructs)
        {
            if(genericArgType.Type == t)
            {
                return genericArgType;
            }
        }

        Struct? s = Module.GetStruct(t);
        if(s != null)
        {
            return s;
        }

        foreach(Module mod in _usings)
        {
            s = mod.GetStruct(t);
            if(s != null)
            {
                return s;
            }
        }

        return null;
    }

    public CustomConstraint? GetConstraint(string customConstraintName, BuildState buildState, string sourcePackage)
    {
        var results = new List<CustomConstraint>();

        CustomConstraint? constraint = Module.GetConstraint(customConstraintName);
        if (constraint != null)
        {
            results.Add(constraint);
        }

        var inaccessible = new List<CustomConstraint>();
        foreach (Module mod in _usings)
        {
            constraint = mod.GetConstraint(customConstraintName);
            if (constraint != null)
            {
                if(constraint.Access == AccessModifier.Export
                    || (constraint.Access == AccessModifier.Public && constraint.SourcePackage == sourcePackage)
                    || Module.Name.IsWithin(constraint.ModuleName()))
                {
                    results.Add(constraint);
                }
                else
                {
                    inaccessible.Add(constraint);
                }
            }
        }

        if (results.Count == 0)
        {
            if (inaccessible.Count > 0)
            {
                buildState.Add(
                    LogRepo.InaccessibleConstraint,
                    $"Can not access constraint '{customConstraintName}' as it is private in another module so can not be accessed.");

                return inaccessible.Count == 1 ? inaccessible[0] : null;
            }

            buildState.Add(LogRepo.UnknownConstraint, $"Unknown constraint: '{customConstraintName}'");
            return null;
        }

        if (results.Count > 1)
        {
            buildState.Add(LogRepo.AmbiguousConstraint, $"Ambiguous constraint reference: '{customConstraintName}'.");
        }

        return results[0];
    }

    public Module? GetModuleWithName(ModuleName moduleName)
    {
        if(ModuleName().Name == moduleName.Name)
        {
            return Module;
        }

        foreach(Module used in _usings)
        {
            if(used.Name.Name == moduleName.Name)
            {
                return used;
            }
        }

        return null;
    }
}

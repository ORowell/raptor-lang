using Raptor.Compilation.Ast;
using Raptor.Compilation.Ast.Abstractions;
using Raptor.Compilation.BuildLogging;
using Raptor.Compilation.Lexing;
using Raptor.Compilation.LlvmWrappers;
using Raptor.Compilation.Manifests;
using Raptor.Compilation.Parsing;
using System.Diagnostics;

namespace Raptor.Compilation.Modules;

[DebuggerDisplay("Name = {Name.Name}")]
public class Module
{
    private readonly Dictionary<string, List<Function>> _functions = new();
    private readonly Dictionary<string, List<GenericFunction>> _genericFunctions = new();

    protected readonly Dictionary<string, Struct> _structs = new();
    private readonly Dictionary<TypeRef, Struct> _structTypeLookup = new();

    private readonly Dictionary<string, GenericStruct> _genericStructs = new();
    private readonly Dictionary<string, CustomConstraint> _constraints = new();

    private readonly Dictionary<string, GlobalVariable> _globalVariables = new();

    public Module(ModuleName name)
    {
        Name = name;
    }

    public ModuleName Name { get; }

    public bool Declared { get; set; } = false;

    public List<BuildState> UsingLocations { get; } = new List<BuildState>();

    public GlobalVariable RegisterGlobalVariable(
        string name,
        TypeRef type,
        AccessModifier access,
        BuildState buildState,
        bool fromLibrary,
        string sourcePackage,
        IExpr init)
    {
        if (_globalVariables.TryGetValue(name, out GlobalVariable? preexisting))
        {
            buildState.Add(
                LogRepo.VariableAlreadyExists,
                $"A global variable with the name '{name}' already exists in the module '{Name.Name}'");
            return preexisting;
        }

        var glob = new GlobalVariable(name, type, access, fromLibrary, sourcePackage, Name, init);
        _globalVariables.Add(name, glob);
        return glob;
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
        string sourcePackage,
        ModuleRegistry moduleRegistry)
    {
        if(!_functions.ContainsKey(name))
        {
            var list = new List<Function>();
            _functions.Add(name, list);
        }

        List<Function> functions = _functions[name];

        if (externSource == ExternSource.C && moduleRegistry.ExternCFunctions.TryGetValue(name, out Function? externFunc))
        {
            functions.Add(externFunc);
            return externFunc;
        }

        TypeRef[] argTypes = args.Select(x => x.Type).ToArray();
        NamedFunctionArgumentTyped[] namedArgs = optionalArgs
            .Select(x => new NamedFunctionArgumentTyped(x.Name, x.Type))
            .ToArray();

        string mangledName = NameMangler.MangleIdentifier(name, argTypes, namedArgs, externSource, Name, isVarargs);

        FunctionLookupResult lookup = GetFunctionSpecific(name, argTypes, namedArgs, moduleRegistry);
        if(lookup.Result == FunctionLookupResultType.StrongMatch)
        {
            if (errorOnDuplicate)
            {
                buildState.Add(
                    LogRepo.DuplicateFunction,
                    $"A function with the name '{name}' already exists in the module '{Name.Name}'");
            }
            return lookup.ExtractFunction();
        }

        var func = new Function(
            name,
            Name,
            mangledName,
            returnType,
            args,
            optionalArgs,
            access,
            externSource,
            @unsafe,
            isVarargs,
            forGenericAnalysis,
            sourcePackage,
            moduleRegistry.Primitives,
            buildState.Location);
        functions.Add(func);

        return func;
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
        ModuleContext moduleContext,
        ExternSource externSource,
        string sourcePackage)
    {
        if(!_genericFunctions.ContainsKey(name))
        {
            var list = new List<GenericFunction>();
            _genericFunctions.Add(name, list);
        }

        if (IsDuplicateGenericFunction(name, args, optionalArgs, genericArgDefinitions, genericConstraints, moduleContext, buildState, sourcePackage))
        {
            buildState.Add(
                LogRepo.DuplicateFunction,
                $"A function with the name '{name}' already exists in the module '{Name.Name}'");
            return;
        }

        _genericFunctions[name].Add(
            new GenericFunction(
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
                Name,
                moduleContext.UsingNames.ToArray(),
                lexerStates,
                externSource,
                sourcePackage));
    }

    private bool IsDuplicateGenericFunction(
        string name,
        FunctionArgumentDescription[] args,
        OptionalFunctionArgumentDescription[] optionalArgs,
        string[] genericArgDefinitions,
        GenericConstraint[] genericConstraints,
        ModuleContext moduleContext,
        BuildState buildState,
        string sourcePackage)
    {
        var totalFunctions = new List<IFunction>();

        if (_functions.TryGetValue(name, out List<Function>? functions))
        {
            totalFunctions.AddRange(functions);
        }

        if (_genericFunctions.TryGetValue(name, out List<GenericFunction>? genericFunctions))
        {
            totalFunctions.AddRange(genericFunctions);
        }

        if (totalFunctions.Count == 0)
        {
            return false;
        }

        GenericLookup genericLookup = GenericHelper.CreateGenericAnalysisLookup(
            $"duplicateCheck_{name}",
            genericArgDefinitions,
            moduleContext,
            buildState,
            genericConstraints,
            sourcePackage);

        TypeRef[] argTypes = args
            .Select(x => x.ToFunctionArgument(moduleContext, genericLookup).Type)
            .ToArray();

        NamedFunctionArgumentTyped[] namedArgs = optionalArgs
            .Select(x => x.ToOptionalFunctionArgument(moduleContext, genericLookup))
            .Select(x => new NamedFunctionArgumentTyped(x.Name, x.Type))
            .ToArray();

        var selected = FunctionSelection.SelectFunctionOverload(
            totalFunctions.ToArray(),
            argTypes,
            namedArgs,
            new ModuleContext(this, moduleContext.ModuleRegistry, moduleContext.ConstraintProvider),
            genericArgDefinitions.Select(x => new GenericArgument(genericLookup[x], true)).ToArray());

        return selected.Result == FunctionLookupResultType.StrongMatch;
    }

    public FunctionLookupResult GetInternalFunction(
        string name,
        TypeRef[] argTypes,
        NamedFunctionArgumentTyped[] namedArgs,
        ModuleRegistry moduleRegistry)
    {
        FunctionLookupResult withoutContext = GetFunctionSpecific(name, argTypes, namedArgs, moduleRegistry);
        
        // Extern functions aren't mangled and so the context type isn't checked anyway
        if(withoutContext.Result == FunctionLookupResultType.StrongMatch)
        {
            return withoutContext;
        }

        FunctionLookupResult withContext = GetFunctionSpecific(
            name,
            [moduleRegistry.BaseModule.MutContextPtr(), .. argTypes],
            namedArgs,
            moduleRegistry);

        if(withContext.Result != FunctionLookupResultType.NoMatch)
        {
            return withContext;
        }

        return withoutContext;
    }

    private FunctionLookupResult GetFunctionSpecific(
        string name,
        TypeRef[] argTypes,
        NamedFunctionArgumentTyped[] namedArgs,
        ModuleRegistry moduleRegistry)
    {
        var totalFunctions = new List<IFunction>();

        if (_functions.TryGetValue(name, out List<Function>? functions))
        {
            totalFunctions.AddRange(functions);
        }

        if(_genericFunctions.TryGetValue(name, out List<GenericFunction>? genericFunctions))
        {
            totalFunctions.AddRange(genericFunctions);
        }

        if (totalFunctions.Count == 0)
        {
            return FunctionLookupResult.NoMatch();
        }

        return FunctionSelection.SelectFunctionOverload(
            totalFunctions.ToArray(),
            argTypes,
            namedArgs,
            new ModuleContext(this, moduleRegistry, new ConstraintProvider()),
            null);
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
        if (_structs.ContainsKey(name))
        {
            buildState.Add(
                LogRepo.DuplicateType,
                $"A type with the name '{name}' already exists in the module '{Name.Name}'.");
            return _structs[name];
        }

        var result = new Struct(
            name,
            type,
            access,
            this,
            structType,
            generatedGenericAnalysisType,
            canBeInitialised,
            fromLibrary,
            sourcePackage,
            finishGeneration);

        _structs.Add(name, result);
        _structTypeLookup.Add(type, result);

        return result;
    }

    public void RegisterGenericStruct(
        string name,
        StructFieldDescription[] fields,
        AccessModifier access,
        string[] genericArgumentDefinitions,
        GenericConstraint[] genericConstraints,
        FunctionExpr[] operatorOverloads,
        StructType structType,
        Dictionary<string, EnumVariantDescription> enumItems,
        BuildState buildState,
        LexerState[] lexerStates,
        ModuleContext moduleContext,
        bool fromLibrary,
        string sourcePackage)
    {
        if (_genericStructs.ContainsKey(name))
        {
            buildState.Add(
                LogRepo.DuplicateType,
                $"A generic type with the name '{name}' already exists in the module '{Name.Name}'.");
            return;
        }

        _genericStructs.Add(
            name,
            new GenericStruct(
                name,
                fields,
                access,
                genericArgumentDefinitions,
                genericConstraints,
                operatorOverloads,
                structType,
                enumItems,
                Name.Name,
                moduleContext.UsingNames.ToArray(),
                buildState,
                lexerStates,
                fromLibrary,
                sourcePackage));
    }

    public void RegisterConstraint(
        string name,
        string[] genericArgDescriptions,
        AccessModifier access,
        ConstraintFunction[] functions,
        LexerState[] lexerStates,
        BuildState buildState,
        ModuleContext moduleContext,
        bool fromLibrary,
        string sourcePackage)
    {
        if (_constraints.ContainsKey(name))
        {
            buildState.Add(
                LogRepo.DuplicateConstraint,
                $"A constraint with the name '{name}' already exists.");
            return;
        }

        _constraints.Add(
            name,
            new CustomConstraint(
                name,
                genericArgDescriptions,
                access,
                functions,
                lexerStates,
                moduleContext.UsingNames.ToArray(),
                fromLibrary,
                sourcePackage,
                this));
    }

    public void AddStructFields(string name, StructField[] structFields)
    {
        if(!_structs.ContainsKey(name))
        {
            throw new CompilerException($"Can not add fields to '{name}' as that struct is not registered.");
        }

        _structs[name].AddFields(structFields);
    }

    public void AddEnumItems(string name, Dictionary<string, EnumVariant> enumItems)
    {
        if (!_structs.ContainsKey(name))
        {
            throw new CompilerException($"Can not add enum items to '{name}' as that struct is not registered.");
        }

        _structs[name].AddEnumItems(enumItems);
    }

    public Struct? GetStruct(string name, GenericArgument[]? genericArgs, ModuleContext moduleContext)
    {
        if (_structs.TryGetValue(name, out Struct? standardLookup))
        {
            return standardLookup;
        }

        if(genericArgs == null)
        {
            return null;
        }

        string mangledName = NameMangler.MangleGeneric(name, genericArgs);
        if(_structs.TryGetValue(mangledName, out Struct? pregeneratedGenericLookup))
        {
            if(pregeneratedGenericLookup.FinishGeneration != null && genericArgs.Any(x => x.ForFunctionSelection))
            {
                var finishGeneration = pregeneratedGenericLookup.FinishGeneration;
                pregeneratedGenericLookup.FinishGeneration = null;
                finishGeneration.FinishGeneration();
            }

            return pregeneratedGenericLookup;
        }

        if (!_genericStructs.TryGetValue(name, out GenericStruct? genericStruct))
        {
            return null;
        }

        bool validGeneration = genericStruct.Generate(mangledName, genericArgs, moduleContext);
        if (!validGeneration)
        {
            return null;
        }

        if (_structs.TryGetValue(mangledName, out Struct? generatedGenericLookup))
        {
            return generatedGenericLookup;
        }

        return null;
    }

    public Struct? GetStruct(TypeRef type)
    {
        if(_structTypeLookup.TryGetValue(type, out Struct? lookup))
        {
            return lookup;
        }

        return null;
    }

    public IEnumerable<Struct> GetAllExportedStructs()
    {
        return _structs.Values.Where(x => !x.GeneratedGenericAnalysisType && !x.FromLibrary);
    }

    public void FinaliseTypeSizes(
        BuildState buildState,
        LlvmInfo llvmInfo,
        Dictionary<TypeRef, Struct> allTypes,
        ModuleRegistry moduleRegistry)
    {
        foreach (Struct c in _structs.Values)
        {
            c.FinaliseTypeSize(llvmInfo, buildState, allTypes, moduleRegistry);
        }
    }

    public Dictionary<TypeRef, Struct> GetAllTypes()
    {
        return _structTypeLookup;
    }

    public void Serialise(ByteWriter writer, Primitives primitives)
    {
        IEnumerable<Struct> exportedStructs = _structs.Values.Where(x => !x.GeneratedGenericAnalysisType && !x.FromLibrary);
        IEnumerable<Function> exportedFunctions = _functions.Values.SelectMany(list => list).Where(x => !x.ForGenericAnalysis && !x.FromLibrary);
        IEnumerable<GenericStruct> exportedGenericStructs = _genericStructs.Values.Where(x => !x.FromLibrary);
        IEnumerable<CustomConstraint> exportedConstraints = _constraints.Values.Where(x => !x.FromLibrary);
        IEnumerable<GenericFunction> exportedGenericFunctions = _genericFunctions.Values.SelectMany(list => list).Where(x => !x.FromLibrary);
        IEnumerable<GlobalVariable> exportedGlobalVariables = _globalVariables.Values.Where(x => !x.FromLibrary);

        if (!exportedStructs.Any() && !exportedFunctions.Any()
            && !exportedGenericStructs.Any() && !exportedGenericFunctions.Any()
            && !exportedConstraints.Any() && !exportedGlobalVariables.Any())
        {
            return;
        }

        writer.WriteString(Name.Name);

        writer.WriteInt(exportedStructs.Count());
        foreach(Struct s in exportedStructs)
        {
            s.Serialise(writer, primitives);
        }

        writer.WriteInt(exportedFunctions.Count());
        foreach(Function func in exportedFunctions)
        {
            func.Serialise(writer, primitives);
        }

        writer.WriteInt(exportedGenericStructs.Count());
        foreach (GenericStruct gs in exportedGenericStructs)
        {
            gs.Serialise(writer);
        }

        writer.WriteInt(exportedConstraints.Count());
        foreach (CustomConstraint constraint in exportedConstraints)
        {
            constraint.Serialise(writer);
        }

        writer.WriteInt(exportedGenericFunctions.Count());
        foreach (GenericFunction genericFunc in exportedGenericFunctions)
        {
            genericFunc.Serialise(writer);
        }

        writer.WriteInt(exportedGlobalVariables.Count());
        foreach(GlobalVariable glob in exportedGlobalVariables)
        {
            glob.Serialise(writer, primitives);
        }
    }

    public static Module Deserialise(
        ByteReader reader,
        string packageName,
        Dictionary<string, TypeRef> typeLookup,
        BuildState buildState,
        ModuleRegistry moduleRegistry,
        CompileOptions compileOptions)
    {
        string name = reader.ReadString();
        var module = moduleRegistry.Get(name, true);

        int structCount = reader.ReadInt();
        for(int i = 0; i < structCount; i++)
        {
            Struct s = Struct.Deserialise(reader, typeLookup, module, moduleRegistry.Primitives);

            Struct newStruct = module.RegisterStruct(
                s.Name,
                s.Type,
                s.Access,
                buildState,
                s.StructType,
                false,
                true,
                true,
                s.SourcePackage,
                null);

            newStruct.AddFields(s.Fields);
            newStruct.Type.AddStructFields(s.Fields);
            newStruct.AddEnumItems(s.EnumItems);
        }

        int functionCount = reader.ReadInt();
        for(int i = 0; i < functionCount; i++)
        {
            Function func = Function.Deserialise(reader, typeLookup, module.Name, moduleRegistry.Primitives);
            module.RegisterFunction(
                func.Name,
                func.ReturnType,
                func.Args,
                func.OptionalArgs,
                ExternSource.Raptor,
                buildState,
                func.Access,
                func.Unsafe,
                true,
                func.IsVarargs,
                false,
                func.SourcePackage,
                moduleRegistry);
        }

        int genericStructCount = reader.ReadInt();
        for (int i = 0; i < genericStructCount; i++)
        {
            GenericStruct.Deserialise(reader, buildState, OutputType.Lib, module, moduleRegistry, packageName, compileOptions);
        }

        int constraintCount = reader.ReadInt();
        for (int i = 0; i < constraintCount; i++)
        {
            CustomConstraint.Deserialise(reader, buildState, OutputType.Lib, module, moduleRegistry, packageName, compileOptions);
        }

        int genericFuncCount = reader.ReadInt();
        for (int i = 0; i < genericFuncCount; i++)
        {
            GenericFunction.Deserialise(reader, buildState, OutputType.Lib, module, moduleRegistry, packageName, compileOptions);
        }

        int globalVarCount = reader.ReadInt();
        for (int i = 0; i < globalVarCount; i++)
        {
            GlobalVariable glob = GlobalVariable.Deserialise(reader, typeLookup, module.Name, moduleRegistry.Primitives);
            module._globalVariables.Add(glob.Name, glob);
        }

        return module;
    }

    public IEnumerable<IFunction> GetFunctions(string functionName, GenericArgument[]? genericArgs)
    {
        if(genericArgs == null)
        {
            if (_functions.TryGetValue(functionName, out List<Function>? funcsUnmangled))
            {
                return funcsUnmangled;
            }

            return new IFunction[0];
        }

        string genericMangled = NameMangler.MangleGeneric(functionName, genericArgs);

        var genericFunctions = new List<IFunction>();
        if (_functions.TryGetValue(genericMangled, out List<Function>? genericMangledFuncs))
        {
            genericFunctions.AddRange(genericMangledFuncs);
        }

        if(_genericFunctions.TryGetValue(functionName, out List<GenericFunction>? genericFuncs))
        {
            genericFunctions.AddRange(genericFuncs.Where(x => x.GenericArgCount() == genericArgs.Length));
        }

        return genericFunctions;
    }

    public CustomConstraint? GetConstraint(string customConstraintName)
    {
        if(!_constraints.TryGetValue(customConstraintName, out CustomConstraint? constraint))
        {
            return null;
        }

        return constraint;
    }

    public GlobalVariable? GetGlobalVariable(string name)
    {
        if(_globalVariables.TryGetValue(name, out GlobalVariable? result))
        {
            return result;
        }

        return null;
    }
}

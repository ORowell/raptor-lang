using Raptor.Compilation.Ast;
using Raptor.Compilation.Ast.Abstractions;
using Raptor.Compilation.BuildLogging;
using Raptor.Compilation.Lexing;
using Raptor.Compilation.Manifests;
using Raptor.Compilation.Parsing;

namespace Raptor.Compilation.Modules;

internal class GenericStruct
{
    private readonly string _name;
    private readonly AccessModifier _access;

    private readonly string[] _genericArgDefinitions;
    private readonly GenericConstraint[] _genericConstraints;

    private readonly StructFieldDescription[] _fields;
    private readonly FunctionExpr[] _operatorOverloads;

    private readonly Dictionary<string, EnumVariantDescription> _enumItems;

    private readonly StructType _structType;
    
    private readonly string _moduleName;
    private readonly string[] _usings;

    private readonly BuildState _buildState;
    private readonly LexerState[] _lexerStates;

    private readonly string _sourcePackage;

    public GenericStruct(
        string name,
        StructFieldDescription[] fields,
        AccessModifier access,
        string[] genericArgumentDefinition,
        GenericConstraint[] genericConstraints,
        FunctionExpr[] operatorOverloads,
        StructType structType,
        Dictionary<string, EnumVariantDescription> enumItems,
        string moduleName,
        string[] usings,
        BuildState buildState,
        LexerState[] lexerStates,
        bool fromLibrary,
        string sourcePackage)
    {
        _name = name;
        _fields = fields;
        _access = access;
        _genericArgDefinitions = genericArgumentDefinition;
        _genericConstraints = genericConstraints;
        _operatorOverloads = operatorOverloads;
        _structType = structType;
        _enumItems = enumItems;
        _moduleName = moduleName;
        _usings = usings;
        _buildState = buildState;
        _lexerStates = lexerStates;
        FromLibrary = fromLibrary;
        _sourcePackage = sourcePackage;
    }

    public bool Export => _access == AccessModifier.Export;

    public bool FromLibrary { get; }

    public bool Generate(string mangledName, GenericArgument[] genericArgs, ModuleContext originalModuleContext)
    {
        if (genericArgs.Length != _genericArgDefinitions.Length)
        {
            _buildState.Add(
                LogRepo.InvalidGenericArgument,
                $"Generic type '{_name}' expects {_genericArgDefinitions.Length} generic arguments, but got {genericArgs.Length}.");
            return false;
        }

        GenericLookup genericLookup = GenericHelper.CreateGenericLookup(genericArgs, _genericArgDefinitions, _sourcePackage);
        bool areAllGenericArgsExported = GenericHelper.AreAllGenericArgsExported(genericArgs, originalModuleContext);

        bool valid = GenericHelper.ValidateGenericArguments(genericArgs, originalModuleContext, _buildState);

        int originalErrorCount = _buildState.BuildLogs.ErrorCount();

        bool forFunctionSelection = genericArgs.Any(x => x.ForFunctionSelection);

        ITopLevelExpr generatedExpr = CreateGeneratedExpr(
            mangledName,
            GenericHelper.AreGenericAnalysisTypes(genericArgs, originalModuleContext),
            areAllGenericArgsExported,
            forFunctionSelection);

        // TODO: should the this and PopulateConstraintProviders be combined? GenericFunction does the same thing.
        ModuleContext moduleContext = GenericHelper.CreateModuleContext(
            genericArgs,
            originalModuleContext,
            _moduleName,
            _usings,
            _buildState);

        GenericHelper.PopulateConstraintProviders(
            originalModuleContext,
            moduleContext,
            genericLookup,
            _buildState,
            _genericConstraints);

        generatedExpr.RegisterTypes(moduleContext, genericLookup);
        if (_buildState.BuildLogs.ErrorCount() != originalErrorCount || !valid)
        {
            return false;
        }

        if (forFunctionSelection)
        {
            return true;
        }

        generatedExpr.ProcessDefinitions(moduleContext, genericLookup);
        if (_buildState.BuildLogs.ErrorCount() != originalErrorCount)
        {
            return true;
        }

        originalModuleContext.ModuleRegistry.RegisterPartiallyGeneratedGenericStruct(
            new PartiallyGeneratedGenericType(
                generatedExpr,
                moduleContext,
                genericLookup,
                _buildState));
        return true;
    }

    public void Serialise(ByteWriter writer)
    {
        GenericHelper.Serialise(writer, _lexerStates, _usings, _access);
    }

    public static void Deserialise(
        ByteReader reader,
        BuildState buildState,
        OutputType outputType,
        Module module,
        ModuleRegistry moduleRegistry,
        string packageName,
        CompileOptions compileOptions)
    {
        (ITopLevelExpr expr, ModuleContext moduleContext) = GenericHelper.Deserialise(
            reader,
            buildState,
            outputType,
            module,
            moduleRegistry,
            packageName,
            compileOptions);

        expr.RegisterTypes(moduleContext, new GenericLookup(packageName));
    }

    private ITopLevelExpr CreateGeneratedExpr(
        string mangledName,
        bool forGenericAnalysis,
        bool areAllGenericArgsExported,
        bool forFunctionSelection)
    {
        bool export = Export;
        
        AccessModifier access = export ? AccessModifier.Export : _access;
        if(access == AccessModifier.Export && !export)
        {
            access = AccessModifier.Public;
        }

        if (_structType == StructType.Struct)
        {
            FunctionExpr[] operatorOverloads = _operatorOverloads
                .Select(x => x.CloneForGeneric(mangledName, forGenericAnalysis, export, _sourcePackage))
                .ToArray();

            return new StructExpr(
                mangledName,
                _fields,
                access,
                _buildState,
                operatorOverloads,
                forGenericAnalysis,
                _sourcePackage,
                forFunctionSelection);
        }
        else if(_structType == StructType.Enum)
        {
            return new EnumExpr(
                mangledName,
                _enumItems,
                access,
                _buildState,
                forGenericAnalysis,
                _sourcePackage,
                forFunctionSelection);
        }
        else
        {
            throw new InvalidOperationException($"Unsupported struct type '{_structType}' for generic type '{_name}'.");
        }
    }
}

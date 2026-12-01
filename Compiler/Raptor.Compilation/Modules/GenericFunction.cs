using Raptor.Compilation.Ast;
using Raptor.Compilation.Ast.Abstractions;
using Raptor.Compilation.BuildLogging;
using Raptor.Compilation.Lexing;
using Raptor.Compilation.Manifests;
using Raptor.Compilation.Parsing;

namespace Raptor.Compilation.Modules;

public class GenericFunction : IFunction
{
    private readonly TypeDescription _returnType;
    private readonly FunctionArgumentDescription[] _args;
    private readonly OptionalFunctionArgumentDescription[] _optionalArgs;
    private readonly bool _unsafe;

    private readonly string[] _genericArgDefinitions;
    private readonly GenericConstraint[] _genericConstraints;

    private readonly IExpr[] _body;

    private readonly BuildState _buildState;
    private readonly LexerState[] _lexerStates;

    private readonly string[] _usings;

    public GenericFunction(
        string name,
        TypeDescription returnType,
        FunctionArgumentDescription[] args,
        OptionalFunctionArgumentDescription[] optionalArgs,
        AccessModifier access,
        bool @unsafe,
        string[] genericArgDefinitions,
        GenericConstraint[] genericConstrants,
        IExpr[] body,
        BuildState buildState,
        ModuleName moduleName,
        string[] usings,
        LexerState[] lexerStates,
        ExternSource externSource,
        string sourcePackage)
    {
        Name = name;
        _returnType = returnType;
        _args = args;
        _optionalArgs = optionalArgs;
        Access = access;
        _unsafe = @unsafe;
        _genericArgDefinitions = genericArgDefinitions;
        _genericConstraints = genericConstrants;
        _body = body;
        _buildState = buildState;
        ModuleName = moduleName;
        _usings = usings;
        _lexerStates = lexerStates;
        IsVarargs = args.Any(a => a.IsVarargs);
        ExternSource = externSource;
        SourcePackage = sourcePackage;

        if(externSource == ExternSource.C)
        {
            throw new CompilerException("Generic functions can't be extern C");
        }
    }

    public string Name { get; }

    public ModuleName ModuleName { get; }
    
    public AccessModifier Access { get; }

    public bool Export => Access == AccessModifier.Export;

    public bool IsVarargs { get; }

    public ExternSource ExternSource { get; }

    public bool FromLibrary => ExternSource != ExternSource.None;
    
    public string SourcePackage { get; }

    public FunctionArgument[]? Args(ModuleContext moduleContext, GenericArgument[]? genericArgs)
    {
        if (genericArgs == null || genericArgs.Length != _genericArgDefinitions.Length)
        {
            return null;
        }

        return _args.Select(
            argDesc => argDesc.ToFunctionArgument(
                moduleContext,
                GenericHelper.CreateGenericLookup(genericArgs, _genericArgDefinitions, SourcePackage, true)))
            .ToArray();
    }

    public OptionalFunctionArgument[]? OptionalArgs(ModuleContext moduleContext, GenericArgument[]? genericArgs)
    {
        if (genericArgs == null || genericArgs.Length != _genericArgDefinitions.Length)
        {
            return null;
        }

        return _optionalArgs.Select(
            argDesc => argDesc.ToOptionalFunctionArgument(
                moduleContext,
                GenericHelper.CreateGenericLookup(genericArgs, _genericArgDefinitions, SourcePackage, true)))
            .ToArray();
    }

    public int GenericArgCount() => _genericArgDefinitions.Length;

    public bool Generate(string mangledName, GenericArgument[] genericArgs, ModuleContext originalModuleContext)
    {
        if (genericArgs.Length != _genericArgDefinitions.Length)
        {
            _buildState.Add(
                LogRepo.InvalidGenericArgument,
                $"Generic function '{Name}' expects {_genericArgDefinitions.Length} generic arguments, but got {genericArgs.Length}.");
            return false;
        }

        GenericLookup genericLookup = GenericHelper.CreateGenericLookup(genericArgs, _genericArgDefinitions, SourcePackage);

        bool valid = GenericHelper.ValidateGenericArguments(genericArgs, originalModuleContext, _buildState);

        int originalErrorCount = _buildState.BuildLogs.ErrorCount();

        bool forGenericAnalysis = GenericHelper.AreGenericAnalysisTypes(genericArgs, originalModuleContext);
        bool areAllGenericArgsExported = GenericHelper.AreAllGenericArgsExported(genericArgs, originalModuleContext);

        bool export = Export && areAllGenericArgsExported;

        AccessModifier access = export ? AccessModifier.Export : Access;
        if (access == AccessModifier.Export && !export)
        {
            access = AccessModifier.Public;
        }

        var generatedExpr = new FunctionExpr(
            mangledName,
            _returnType,
            _args,
            _optionalArgs,
            access,
            _unsafe,
            null,
            _body,
            _buildState,
            forGenericAnalysis,
            SourcePackage);

        ModuleContext moduleContext = GenericHelper.CreateModuleContext(
            genericArgs,
            originalModuleContext,
            ModuleName.Name,
            _usings,
            _buildState);

        GenericHelper.PopulateConstraintProviders(
            originalModuleContext,
            moduleContext,
            genericLookup,
            _buildState,
            _genericConstraints);

        if (!valid)
        {
            return false;
        }

        generatedExpr.ProcessDefinitions(moduleContext, genericLookup);
        if (_buildState.BuildLogs.ErrorCount() != originalErrorCount)
        {
            return true;
        }

        moduleContext.ModuleRegistry.RegisterPartiallyGeneratedGenericFunction(
            new PartiallyGeneratedGenericFunction(
                generatedExpr,
                moduleContext,
                genericLookup,
                _genericConstraints,
                originalModuleContext,
                _buildState,
                Name));

        return true;
    }

    public void Serialise(ByteWriter writer)
    {
        GenericHelper.Serialise(writer, _lexerStates, _usings, Access);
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

        expr.ProcessDefinitions(moduleContext, new GenericLookup(packageName));
    }
}

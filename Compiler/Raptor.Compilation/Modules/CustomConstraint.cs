using Raptor.Compilation.Ast;
using Raptor.Compilation.Ast.Abstractions;
using Raptor.Compilation.BuildLogging;
using Raptor.Compilation.Lexing;
using Raptor.Compilation.LlvmWrappers;
using Raptor.Compilation.Manifests;
using System.Text;

namespace Raptor.Compilation.Modules;

public class CustomConstraint
{
    private readonly string _name;

    private readonly LexerState[] _lexerStates;
    private readonly string[] _usings;
    private readonly Module _module;

    public CustomConstraint(
        string name,
        string[] genericTypeNames,
        AccessModifier access,
        ConstraintFunction[] functions,
        LexerState[] lexerStates,
        string[] usings,
        bool fromLibrary,
        string sourcePackage,
        Module module)
    {
        _name = name;
        GenericTypeNames = genericTypeNames;
        Access = access;
        Functions = functions;
        _lexerStates = lexerStates;
        _usings = usings;
        FromLibrary = fromLibrary;
        SourcePackage = sourcePackage;
        _module = module;
    }

    public ConstraintFunction[] Functions { get; }

    public string[] GenericTypeNames { get; }

    public AccessModifier Access { get; }

    public bool Export => Access == AccessModifier.Export;

    public bool FromLibrary { get; }

    public string SourcePackage { get; }

    public ModuleName ModuleName() => _module.Name;

    public Function[] GetFunctions(
        ModuleContext moduleContext,
        GenericArgument[] constraintGenericArgs,
        BuildState buildState)
    {
        return GetFunctions(moduleContext, constraintGenericArgs, buildState, GenericTypeNames, Functions, _name, SourcePackage);
    }

    public static Function[] GetFunctions(
        ModuleContext moduleContext,
        GenericArgument[] constraintGenericArgs,
        BuildState buildState,
        string[] genericTypeNames,
        ConstraintFunction[] functions,
        string constraintName,
        string sourcePackage)
    {
        GenericLookup constraintGenericLookup = GenericHelper.CreateGenericLookup(constraintGenericArgs, genericTypeNames, sourcePackage);

        var result = new List<Function>();
        foreach (ConstraintFunction func in functions)
        {
            TypeRef[] args = func.Args.Select(x => x.Type.ToType(moduleContext, constraintGenericLookup)).ToArray();

            FunctionLookupResult lookup = moduleContext.GetFunction(func.Name, args, [], null, sourcePackage, false);
            Function? function = lookup.TryExtractFunction() as Function;
            if (function != null)
            {
                result.Add(function);
            }

            if (lookup.Result != FunctionLookupResultType.StrongMatch && lookup.Result != FunctionLookupResultType.WeakMatch)
            {
                var sb = new StringBuilder(100);
                sb.Append($"Constraint {constraintName} not met. Missing {func.Name}(");
                sb.Append(string.Join(',', args.Select(x => x.DisplayString())));
                sb.Append(")");

                buildState.Add(LogRepo.InvalidGenericArgument, sb.ToString());
            }
        }

        return result.ToArray();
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

        expr.RegisterTypes(moduleContext, new GenericLookup(packageName));
    }
}

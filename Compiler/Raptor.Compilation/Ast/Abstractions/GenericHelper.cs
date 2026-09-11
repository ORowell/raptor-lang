using Raptor.Compilation.BuildLogging;
using Raptor.Compilation.Lexing;
using Raptor.Compilation.LlvmWrappers;
using Raptor.Compilation.Manifests;
using Raptor.Compilation.Modules;
using Raptor.Compilation.Parsing;

namespace Raptor.Compilation.Ast.Abstractions;

public static class GenericHelper
{
    public static bool ValidateGenericArguments(
        GenericArgument[] genericArgs,
        ModuleContext originalModuleContext,
        BuildState buildState)
    {
        bool valid = true;
        for (int i = 0; i < genericArgs.Length; i++)
        {
            GenericArgument arg = genericArgs[i];

            if (arg.Type == originalModuleContext.Void)
            {
                buildState.Add(
                    LogRepo.InvalidGenericArgument,
                    $"Generic argument cannot be 'void' type.");
                valid = false;
                continue;
            }

            if (arg.Type.Mut)
            {
                buildState.Add(
                    LogRepo.InvalidGenericArgument,
                    $"Generic argument cannot be mutable.");
                valid = false;
                continue;
            }
        }

        return valid;
    }

    public static GenericLookup CreateGenericAnalysisLookup(
        string genericAnalysisStructLabel,
        string[] genericArgumentDefinitions,
        ModuleContext moduleContext,
        BuildState buildState,
        GenericConstraint[] constraints,
        string sourcePackage)
    {
        var genericLookup = new GenericLookup(sourcePackage);
        foreach(string definition in genericArgumentDefinitions)
        {
            TypeRef type = CreateGenericAnalysisStruct(
                genericAnalysisStructLabel,
                moduleContext,
                buildState,
                sourcePackage);

            genericLookup.Add(definition, type);
        }

        foreach (GenericConstraint constraint in constraints)
        {
            constraint.RegisterRequiredAnalysisFunctions(moduleContext, buildState, genericLookup, sourcePackage);
        }

        return genericLookup;
    }

    private static TypeRef CreateGenericAnalysisStruct(
        string genericAnalysisStructLabel,
        ModuleContext moduleContext,
        BuildState buildState,
        string sourcePackage)
    {
        string name = $"{genericAnalysisStructLabel}_{Guid.NewGuid().ToString().Replace("-", null)}";
        TypeRef type = TypeRef.Struct(name, moduleContext.ModuleName());

        moduleContext.RegisterStruct(
            name,
            type,
            AccessModifier.Export,
            buildState,
            StructType.Struct,
            true,
            false,
            false,
            sourcePackage,
            null);

        return type;
    }

    public static GenericLookup CreateGenericLookup(
        GenericArgument[] genericArguments,
        string[] genericArgDefinitions,
        string sourcePackage,
        bool forFunctionSelection = false)
    {
        var genericLookup = new GenericLookup(sourcePackage, forFunctionSelection || genericArguments.Any(x => x.ForFunctionSelection));

        for (int i = 0; i < genericArgDefinitions.Length; i++)
        {
            string argName = genericArgDefinitions[i];
            TypeRef argTypeRef = genericArguments[i].Type;
            genericLookup.Add(argName, argTypeRef);
        }

        return genericLookup;
    }

    public static bool AreAllGenericArgsExported(GenericArgument[] genericArgs, ModuleContext moduleContext)
    {
        foreach (GenericArgument genericArg in genericArgs)
        {
            Struct? s = moduleContext.GetStruct(genericArg.Type);
            if (s != null && !s.Export)
            {
                return false;
            }
        }

        return true;
    }

    public static ModuleContext CreateModuleContext(
        GenericArgument[] genericArgs,
        ModuleContext originalModuleContext,
        string moduleName,
        string[] usings,
        BuildState buildState)
    {
        var genericArgStructs = new List<Struct>();
        foreach (GenericArgument genericArg in genericArgs)
        {
            Struct? s = originalModuleContext.GetStruct(genericArg.Type);
            if (s != null)
            {
                genericArgStructs.Add(s);
            }
        }

        var moduleContext = new ModuleContext(
            originalModuleContext.ModuleRegistry.Get(moduleName, false),
            originalModuleContext.ModuleRegistry,
            genericArgStructs.ToArray(),
            originalModuleContext.ConstraintProvider);

        foreach (string usingName in usings)
        {
            Module usingModule = originalModuleContext.ModuleRegistry.Get(usingName, false);
            moduleContext.AddUsing(usingModule, buildState, false);
        }

        return moduleContext;
    }

    public static void ValidateConstraints(
        AccessModifier access,
        GenericConstraint[] genericConstraints,
        ModuleContext moduleContext,
        BuildState buildState,
        string sourcePackage)
    {
        if (access != AccessModifier.Private)
        {
            foreach (GenericConstraint constraint in genericConstraints)
            {
                if (constraint.ConstraintType != GenericConstraintType.Custom)
                {
                    continue;
                }

                string customConstraintName =
                    constraint.CustomConstraintName
                    ?? throw new CompilerException("Custom constraint name missing.");

                CustomConstraint? customConstraint = moduleContext.GetConstraint(customConstraintName, buildState, sourcePackage);
                if (customConstraint == null)
                {
                    // Logging handled in the method
                    continue;
                }

                if (customConstraint.Access != AccessModifier.Public && customConstraint.Access != AccessModifier.Export)
                {
                    buildState.Add(
                        LogRepo.InvalidGenericConstraints,
                        $"Can not use {customConstraintName} on a public function as it is private.");
                }
            }
        }
    }

    public static bool AreGenericAnalysisTypes(GenericArgument[] genericArgs, ModuleContext moduleContext)
    {
        foreach (GenericArgument arg in genericArgs)
        {
            Struct? s = moduleContext.GetStruct(arg.Type.BaseType());
            if (s == null)
            {
                continue;
            }

            if (s.GeneratedGenericAnalysisType)
            {
                return true;
            }
        }

        return false;
    }

    public static void PopulateConstraintProviders(
        ModuleContext originalModuleContext,
        ModuleContext moduleContext,
        GenericLookup genericLookup,
        BuildState buildState,
        GenericConstraint[] genericConstraints)
    {
        foreach (GenericConstraint constraint in genericConstraints)
        {
            var provider = new ConstraintProviderLookup(constraint, originalModuleContext, genericLookup, buildState);
            moduleContext.ConstraintProvider.Add(provider);
        }
    }

    public static void Serialise(ByteWriter writer, LexerState[] lexerStates, string[] usings, AccessModifier access)
    {
        writer.WriteInt(usings.Length);
        foreach (string @using in usings)
        {
            writer.WriteString(@using);
        }

        writer.WriteInt((int)access);

        writer.WriteInt(lexerStates.Length);
        foreach (LexerState state in lexerStates)
        {
            state.Serialise(writer);
        }
    }

    public static (ITopLevelExpr, ModuleContext) Deserialise(
        ByteReader reader,
        BuildState buildState,
        OutputType outputType,
        Module module,
        ModuleRegistry moduleRegistry,
        string packageName,
        CompileOptions compileOptions)
    {
        int usingsCount = reader.ReadInt();
        var usings = new string[usingsCount];
        for (int i = 0; i < usingsCount; i++)
        {
            usings[i] = reader.ReadString();
        }

        var accessModifier = (AccessModifier)reader.ReadInt();

        var lexerStates = new List<LexerState>();

        lexerStates.Add(LexerState.SimpleToken(Tokens.Module, buildState.Location));
        lexerStates.Add(LexerState.Identifier(module.Name.Name, buildState.Location));
        lexerStates.Add(LexerState.SimpleToken(';', buildState.Location));

        foreach (string @using in usings)
        {
            if(@using == string.Empty)
            {
                continue;
            }

            lexerStates.Add(LexerState.SimpleToken(Tokens.Using, buildState.Location));
            lexerStates.Add(LexerState.Identifier(@using, buildState.Location));
            lexerStates.Add(LexerState.SimpleToken(';', buildState.Location));
        }

        int? accessToken = accessModifier switch
        {
            AccessModifier.Private => null,
            AccessModifier.Get => Tokens.Get,
            AccessModifier.Public => Tokens.Pub,
            AccessModifier.Export => Tokens.Export,
            _ => throw new NotImplementedException(),
        };

        if (accessToken != null)
        {
            lexerStates.Add(LexerState.SimpleToken(accessToken.Value, buildState.Location));
        }

        int lexerStatesCount = reader.ReadInt();
        for (int i = 0; i < lexerStatesCount; i++)
        {
            lexerStates.Add(LexerState.Deserialise(reader));
        }

        var stateLexer = new StateLexer(lexerStates, buildState.BuildLogs);
        var parser = new Parser(stateLexer, outputType, true, moduleRegistry.Primitives, packageName, compileOptions);

        FileAst fileAst = parser.ParseTopLevel(moduleRegistry);
        ITopLevelExpr[] ast = fileAst.Ast;
        if (ast.Length != 1)
        {
            throw new CompilerException("Could not parse generic provided by library.");
        }

        var moduleContext = new ModuleContext(module, moduleRegistry, new ConstraintProvider());
        foreach (string @using in usings)
        {
            if(@using == string.Empty)
            {
                continue;
            }

            moduleContext.AddUsing(moduleRegistry.Get(@using, false), buildState);
        }

        return (ast[0], moduleContext);
    }
}

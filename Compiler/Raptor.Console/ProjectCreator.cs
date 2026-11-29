using Raptor.Compilation;
using Raptor.Compilation.BuildLogging;

namespace Raptor.Console;

public static class ProjectCreator
{
    public static void Create(string[] args, ILogger logger)
    {
        if (args.Length < 3)
        {
            logger.LogError("You must specify a project name and output type when using the '/new' switch.");
            return;
        }

        string projectName = args[1];
        OutputType outputType = args[2].ToLower() switch
        {
            "exe" => OutputType.Exe,
            "lib" => OutputType.Lib,
            _ => throw new ArgumentException("Invalid output type specified. Expected 'Exe' or 'Lib'.")
        };

        Create(projectName, outputType, logger);
    }

    private static void Create(string projectName, OutputType outputType, ILogger logger)
    {
        if (Directory.Exists(projectName))
        {
            logger.LogError($"A directory with the name '{projectName}' already exists.");
            return;
        }

        try
        {
            Directory.CreateDirectory(projectName);

            string fileName = outputType == OutputType.Exe ? "Main.raptor" : "Example.raptor";
            CreateMain(projectName, outputType, fileName);
            CreateMeta(projectName, outputType, fileName);

            logger.LogSuccess($"Project '{projectName}' created successfully.");
        }
        catch (Exception ex)
        {
            logger.LogError($"Failed to create project '{projectName}': {ex.Message}");
        }
    }

    private static void CreateMain(string projectName, OutputType outputType, string fileName)
    {
        string moduleName = outputType == OutputType.Exe ? "Main" : projectName;
        string functionName = outputType == OutputType.Exe ? "Main" : "ExampleFunc";

        string contents = $@"module {moduleName};

extern printf(str i8*);

fn {functionName}()
{{
    // TODO: I really need to make a proper API for console logging...
    unsafe(CallUnsafe)
    {{
        printf(CStr(""Hello, world!\n""));
    }}
}}";

        File.WriteAllText(Path.Combine(projectName, fileName), contents);
    }

    private static void CreateMeta(string projectName, OutputType outputType, string fileName)
    {
        string contents = $@"module Main;

using Meta;

fn GetProject(flags CompileFlags*) Project*
{{
    files var mut = List!<string>();
    libs var mut = List!<IncludedLibrary>();

    // You can add new files here to be included in the project.
    Add!<string>(&files, ""{fileName}"");
    
    // Include the standard library
    Add!<IncludedLibrary>(
        &libs,
        IncludedLibrary {{ name: ""Raptor"", minimumVersion: MinProjectVersion(), maximumVersion: MaxProjectVersion(), source: LibrarySource::Raptor }});

    additionalCompileFlags var mut = List!<AdditionalCompileFlag>();

    return Make!<Project>(Project
    {{
        name: ""{projectName}"",
        version: ProjectVersion {{ major: 0, minor: 0, patch: 1, description: ""prerelease"" }},
        outputType: OutputType::{outputType},
        debugSymbols: true,
        optimisationLevel: OptimisationLevel::None,
        files: files,
        libraries: libs,
        isMetaProgram: false,
        additionalCompileFlags: additionalCompileFlags
    }});
}}

fn Analyse(buildLogs BuildLog[+] mut*, flags CompileFlags*, ast TypedAst*)
{{
    // You can add custom logic here to analyse the typed AST
}}

fn OnSuccess(buildLogs BuildLog[], flags CompileFlags*)
{{
    // You can add custom logic here to handle build successes, such as logging information or notifying the user.
}}

fn OnFailure(buildLogs BuildLog[], flags CompileFlags*)
{{
    // You can add custom logic here to handle build failures, such as logging errors or notifying the user.
}}";

        File.WriteAllText(Path.Combine(projectName, "Meta.raptor"), contents);
    }
}

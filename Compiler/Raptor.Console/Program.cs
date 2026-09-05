using Raptor.Compilation;
using System.Diagnostics;

namespace Raptor.Console;

internal class Program
{
    public static void Main(string[] args)
    {
        var logger = new Logger(string.Empty);

        if (args.Length > 0 && args[0].ToLower() == "/new")
        {
            ProjectCreator.Create(args, logger);
            return;
        }

        var outputType = OutputType.Exe;
        string outputName = "test";
        var files = new List<string>();
        bool withInternals = true;
        bool debugSymbols = false;
        bool unsafeExtern = true;
        bool isMetaProgram = false;

        foreach (string current in args)
        {
            if (current.ToLower().StartsWith("-outputName:".ToLower()))
            {
                string[] split = current.Split(':');
                outputName = split[1];
                continue;
            }

            if (current.ToLower().StartsWith("-outputType:".ToLower()))
            {
                string[] split = current.Split(':');
                if (!Enum.TryParse(split[1], out outputType))
                {
                    logger.Log("Unknown value for 'outputType'. Expected 'Exe' or 'Lib'. Defaulting to 'Exe'");
                    outputType = OutputType.Exe;
                }
                continue;
            }

            if (current.ToLower() == "-noInternals".ToLower())
            {
                withInternals = false;
                continue;
            }

            if(current.ToLower() == "-debugSymbols".ToLower())
            {
                debugSymbols = true;
                continue;
            }

            if (current.ToLower() == "-noUnsafeExtern".ToLower())
            {
                unsafeExtern = false;
                continue;
            }

            if(current.ToLower() == "/meta")
            {
                isMetaProgram = true;
                continue;
            }

            if(current.ToLower() == "/new")
            {
                logger.LogError("The '/new' argument must be the first argument.");
                return;
            }

            files.Add(current);
        }

        logger = isMetaProgram
            ? new Logger("Meta")
            : new Logger(outputName);

        var libraries = new List<IncludedLibrary>();
        if(withInternals)
        {
            libraries.Add(new IncludedLibrary("internals", ApplicationVersion.Min, ApplicationVersion.Max));
        }

        if (outputType == OutputType.Exe)
        {
            // libraries.Add(new IncludedLibrary("test", false));
        }

        Stopwatch sw = Stopwatch.StartNew();

#if !DEBUG
        try
        {
#endif
            Compiler.Compile(
                new CompileOptions(
                    files.ToArray(),
                    OptimisationLevel.None,
                    outputType,
                    libraries.ToArray(),
                    outputName,
                    new ApplicationVersion(0, 1, 2, "prerelease"),
                    debugSymbols,
                    unsafeExtern,
                    isMetaProgram),
                logger,
                null);
#if !DEBUG
        }
        catch (CompilerException e)
        {
            logger.LogError($"A fatal error was detected during compilation: {e.Message}.");
        }
        catch(Exception)
        {
            logger.LogError("A fatal error was detected during compilation.");
        }
#endif

        new Logger(string.Empty).LogSuccess($"Overall compilation completed in {sw.ElapsedMilliseconds}ms.");
    }
}

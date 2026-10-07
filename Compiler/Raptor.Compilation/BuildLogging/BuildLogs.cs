using Raptor.Compilation.Lexing;
using System.Collections.Concurrent;

namespace Raptor.Compilation.BuildLogging;

public class BuildLogs
{
    private readonly ConcurrentBag<BuildLog> _info;
    private readonly ConcurrentBag<BuildLog> _warnings;
    private readonly ConcurrentBag<BuildLog> _errors;

    public BuildLogs(ILogger logger)
    {
        _info = new ConcurrentBag<BuildLog>();
        _warnings = new ConcurrentBag<BuildLog>();
        _errors = new ConcurrentBag<BuildLog>();

        Logger = logger;
    }

    public ILogger Logger { get; }

    public bool Errored()
    {
        return _errors.Any();
    }

    public int ErrorCount()
    {
        return _errors.Count;
    }

    public BuildLog[] GetInfo()
    {
        return _info.ToArray();
    }

    public BuildLog[] GetWarnings()
    {
        return _warnings.ToArray();
    }

    public BuildLog[] GetErrors()
    {
        return _errors.ToArray();
    }

    public void Add(bool compilerGenerated, string code, string description, CodeLocation location, BuildLogLevel? logLevel)
    {
        // TODO: make this change depending on the log as some should be warn/info
        BuildLogLevel logType = logLevel ?? BuildLogLevel.Error;

        var result = new BuildLog(compilerGenerated, code, logType, description, location);

        switch (logType)
        {
            case BuildLogLevel.Info:
                _info.Add(result);
                break;
            case BuildLogLevel.Warn:
                _warnings.Add(result);
                break;
            case BuildLogLevel.Error:
                _errors.Add(result);
                break;
            default:
                throw new CompilerException($"Unknown build log type: {logType}");
        }

        Logger.Log(result);
    }
}

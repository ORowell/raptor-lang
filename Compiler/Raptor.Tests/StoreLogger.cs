using Raptor.Compilation.BuildLogging;

namespace Raptor.Tests;

public class StoreLogger : ILogger
{
    public StoreLogger()
    {
        BuildLogs = new List<BuildLog>();
        StringLogs = new List<string>();
    }

    public List<BuildLog> BuildLogs { get; }

    public List<string> StringLogs { get; }

    public void Log(BuildLog log)
    {
        BuildLogs.Add(log);
    }

    public void Log(string message)
    {
        StringLogs.Add(message);
    }

    public void LogSuccess(string message)
    { }

    public void LogWarning(string message)
    {
        StringLogs.Add(message);
    }

    public void LogError(string message)
    { }

    public void PushProjectLayer(string project)
    { }

    public void PopProjectLayer()
    { }
}

namespace Raptor.Compilation.BuildLogging;

public interface ILogger
{
    void Log(BuildLog log);

    void Log(string message);

    void LogSuccess(string message);

    void LogWarning(string message);

    void LogError(string message);

    void PushProjectLayer(string project);

    void PopProjectLayer();
}

using Raptor.Compilation;
using Raptor.Compilation.BuildLogging;
using SysConsole = System.Console;

namespace Raptor.Console;

internal class Logger : ILogger
{
    private readonly Stack<string> _projects;
    private string _currentProjectName;
    private string _arrows;

    public Logger(string initialProjectName)
    {
        _projects = new Stack<string>();
        _currentProjectName = initialProjectName;
        _arrows = string.Empty;
    }

    public void Log(BuildLog log)
    {
        ConsoleColor defaultColour = SysConsole.ForegroundColor;

        string type;
        switch (log.LogType)
        {
            case BuildLogLevel.Info:
                type = "INFO";
                SysConsole.ForegroundColor = defaultColour;
                break;
            case BuildLogLevel.Warn:
                type = "WARN";
                SysConsole.ForegroundColor = ConsoleColor.DarkYellow;
                break;
            case BuildLogLevel.Error:
                type = "ERROR";
                SysConsole.ForegroundColor = ConsoleColor.Red;
                break;
            default:
                throw new CompilerException($"Unexpected build log type: {log.LogType}.");
        }

        Log($"[{type}] {log.Location.File} line {log.Location.LineNumber} {log.Code} - {log.Description}");
        SysConsole.ForegroundColor = defaultColour;
    }

    public void Log(string message)
    {
        if(string.IsNullOrEmpty(_currentProjectName))
        {
            SysConsole.WriteLine(message);
            return;
        }

        SysConsole.WriteLine($"{_arrows} [{_currentProjectName}] {message}");
    }

    public void LogSuccess(string message)
    {
        LogWithColour(message, ConsoleColor.Green);
    }

    public void LogWarning(string message)
    {
        LogWithColour(message, ConsoleColor.DarkYellow);
    }

    public void LogError(string message)
    {
        LogWithColour(message, ConsoleColor.Red);
    }

    public void PushProjectLayer(string projectName)
    {
        SysConsole.WriteLine();
        _projects.Push(_currentProjectName);
        _currentProjectName = projectName;
        _arrows += ">";
    }

    public void PopProjectLayer()
    {
        _currentProjectName = _projects.Pop();
        _arrows = _arrows.Substring(0, _arrows.Length - 1);
        SysConsole.WriteLine();
    }

    private void LogWithColour(string message, ConsoleColor colour)
    {
        ConsoleColor previousColour = SysConsole.ForegroundColor;
        SysConsole.ForegroundColor = colour;

        Log(message);

        SysConsole.ForegroundColor = previousColour;
    }
}

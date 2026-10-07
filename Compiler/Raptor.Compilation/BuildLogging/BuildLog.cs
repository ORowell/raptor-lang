using Raptor.Compilation.Lexing;

namespace Raptor.Compilation.BuildLogging;

public class BuildLog
{
    public BuildLog(bool compilerGenerated, string code, BuildLogLevel logType, string description, CodeLocation location)
    {
        CompilerGenerated = compilerGenerated;
        Code = code;
        LogType = logType;
        Description = description;
        Location = location;
    }

    public bool CompilerGenerated { get; }

    public string Code { get; }

    public BuildLogLevel LogType { get; }

    public string Description { get; }

    public CodeLocation Location { get; }

    public override bool Equals(object? obj)
    {
        return obj is BuildLog log &&
               Code == log.Code &&
               LogType == log.LogType &&
               Description == log.Description &&
               Location.File == log.Location.File &&
               Location.LineNumber == log.Location.LineNumber;
    }

    public override int GetHashCode()
    {
        return HashCode.Combine(Code, Description, Location.File, Location.LineNumber);
    }
}

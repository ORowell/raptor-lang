using Raptor.Compilation.Lexing;

namespace Raptor.Compilation.BuildLogging;

// TODO: should this be a struct?
// TODO: probably don't need to store the build logs in all of these - could just pass them through during analysis
public class BuildState
{
    public BuildState(CodeLocation location, BuildLogs buildLogs)
    {
        Location = location;
        BuildLogs = buildLogs;
    }

    public CodeLocation Location { get; }

    public BuildLogs BuildLogs { get; }

    public void Add(string code, string description, BuildLogLevel? logLevel = null)
    {
        BuildLogs.Add(true, code, description, Location, logLevel);
    }
}

namespace Raptor.Compilation;

public class CompileOptions
{
    public CompileOptions(
        string[] files,
        OptimisationLevel optimisationLevel,
        OutputType outputType,
        IncludedLibrary[] libraries,
        string name,
        ApplicationVersion version,
        bool debugSymbols,
        bool unsafeExtern,
        bool isMetaProgram,
        Dictionary<string, string> allFlags)
    {
        Files = files;
        OptimisationLevel = optimisationLevel;
        OutputType = outputType;
        Libraries = libraries;
        Name = name;
        Version = version;
        DebugSymbols = debugSymbols;
        UnsafeExtern = unsafeExtern;
        IsMetaProgram = isMetaProgram;
        AllFlags = allFlags;
    }

    public string[] Files { get; }

    public OptimisationLevel OptimisationLevel { get; }

    public OutputType OutputType { get; }

    public IncludedLibrary[] Libraries { get; }

    public string Name { get; }

    public ApplicationVersion Version { get; }

    public bool DebugSymbols { get; }

    public bool UnsafeExtern { get; }

    public bool IsMetaProgram { get; }

    public Dictionary<string, string> AllFlags { get; }
}

public enum OptimisationLevel
{
    None = 0,
    Less = 1,
    Default = 2,
    Full = 3,
}

public enum OutputType
{
    Exe = 0,
    Lib = 1,
}

public class IncludedLibrary
{
    public IncludedLibrary(string name, ApplicationVersion minimumVersion, ApplicationVersion maximumVersion)
    {
        Name = name;
        MinimumVersion = minimumVersion;
        MaximumVersion = maximumVersion;
    }

    public string Name { get; }

    public ApplicationVersion MinimumVersion { get; }

    public ApplicationVersion MaximumVersion { get; }
}

public class ApplicationVersion
{
    public static readonly ApplicationVersion Min = new ApplicationVersion(0, 0, 0, string.Empty);
    public static readonly ApplicationVersion Max = new ApplicationVersion(int.MaxValue, int.MaxValue, int.MaxValue, string.Empty);

    public ApplicationVersion(int major, int minor, int patch, string description)
    {
        Major = major;
        Minor = minor;
        Patch = patch;
        Description = description;
    }

    public int Major { get; }

    public int Minor { get; }

    public int Patch { get; }

    public string Description { get; }

    public override string ToString() => $"{Major}.{Minor}.{Patch}-{Description}";
}

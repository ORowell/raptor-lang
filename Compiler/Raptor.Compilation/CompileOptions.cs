using Raptor.Compilation.Meta;

namespace Raptor.Compilation;

public record CompileOptions(
    string[] Files,
    OptimisationLevel OptimisationLevel,
    OutputType OutputType,
    IncludedLibrary[] Libraries,
    string Name,
    ApplicationVersion Version,
    bool DebugSymbols,
    bool UnsafeExtern,
    bool IsMetaProgram,
    Dictionary<string, string> AllFlags,
    bool EmitIiToFile);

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

public record IncludedLibrary(
    string Name,
    ApplicationVersion MinimumVersion,
    ApplicationVersion MaximumVersion,
    LibrarySource Source);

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

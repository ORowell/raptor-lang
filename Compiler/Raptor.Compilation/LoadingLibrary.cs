using Raptor.Compilation.Manifests;

namespace Raptor.Compilation;

public class LoadingLibrary
{
    public LoadingLibrary(
        string name,
        ApplicationVersion version,
        IncludedLibrary[] dependencies,
        ByteReader reader)
    {
        Name = name;
        Version = version;
        Dependencies = dependencies;
        Reader = reader;
        Loaded = false;
    }

    public string Name { get; }

    public ApplicationVersion Version { get; }

    public IncludedLibrary[] Dependencies { get; }

    public ByteReader Reader { get; }

    public bool Loaded { get; set; }

    public bool Satisfies(ApplicationVersion min, ApplicationVersion max)
    {
        // Major version is outside the range
        if(Version.Major < min.Major || Version.Major > max.Major)
        {
            return false;
        }

        // Major version is the same as min major version, but minor version is too low
        if (Version.Major == min.Major && Version.Minor < min.Minor)
        {
            return false;
        }

        // Major version is the same as max major version, but minor version is too high
        if (Version.Major == max.Major && Version.Minor > max.Minor)
        {
            return false;
        }

        // Major and minor versions are the same as min, but patch version is too low
        if (Version.Major == min.Major && Version.Minor == min.Minor && Version.Patch < min.Patch)
        {
            return false;
        }

        // Major and minor versions are the same as max, but patch version is too high
        if (Version.Major == max.Major && Version.Minor == max.Minor && Version.Patch > max.Patch)
        {
            return false;
        }

        return true;
    }
}

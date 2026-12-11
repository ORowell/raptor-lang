using System.Runtime.InteropServices;

namespace Raptor.Compilation;

// Has to match Internals
public enum OperatingSystemKind
{
    Windows = 0,
    Linux = 1,
}

/// <summary>
/// Describes the platform being compiled for: the LLVM target triple, file naming conventions and the tools used to
/// link the output. Currently the target is always the platform the compiler is running on.
/// </summary>
public sealed class TargetPlatform
{
    private TargetPlatform(
        OperatingSystemKind operatingSystem,
        string triple,
        string objectExtension,
        string staticLibraryExtension,
        string executableExtension)
    {
        OperatingSystem = operatingSystem;
        Triple = triple;
        ObjectExtension = objectExtension;
        StaticLibraryExtension = staticLibraryExtension;
        ExecutableExtension = executableExtension;

        BuiltInCompileFlags = new Dictionary<string, string>
        {
            { "raptor.windows", (operatingSystem == OperatingSystemKind.Windows).ToString().ToLowerInvariant() },
            { "raptor.linux", (operatingSystem == OperatingSystemKind.Linux).ToString().ToLowerInvariant() },
        };
    }

    public static TargetPlatform Current { get; } = DetectHost();

    public OperatingSystemKind OperatingSystem { get; }

    public string Triple { get; }

    /// <summary>
    /// Includes the leading '.', e.g. ".obj" on Windows and ".o" on Linux.
    /// </summary>
    public string ObjectExtension { get; }

    /// <summary>
    /// Includes the leading '.', e.g. ".lib" on Windows and ".a" on Linux.
    /// </summary>
    public string StaticLibraryExtension { get; }

    /// <summary>
    /// Includes the leading '.' when there is one, e.g. ".exe" on Windows and "" on Linux.
    /// </summary>
    public string ExecutableExtension { get; }

    public bool IsWindows => OperatingSystem == OperatingSystemKind.Windows;

    /// <summary>
    /// Compile flags that are always available to #compileFlag, so code can depend on the platform. Flags passed to
    /// the compiler or set by a meta program take precedence.
    /// </summary>
    public IReadOnlyDictionary<string, string> BuiltInCompileFlags { get; }

    public string ObjectFileName(string name) => $"{name}{ObjectExtension}";

    public string StaticLibraryFileName(string name) => $"{name}{StaticLibraryExtension}";

    public string ExecutableFileName(string name) => $"{name}{ExecutableExtension}";

    private static TargetPlatform DetectHost()
    {
        // The process architecture rather than the OS's, as meta programs are JIT compiled and run inside this process
        string arch = RuntimeInformation.ProcessArchitecture switch
        {
            Architecture.X64 => "x86_64",
            Architecture.Arm64 => "aarch64",
            var other => throw new PlatformNotSupportedException($"The {other} architecture is not supported."),
        };

        if (System.OperatingSystem.IsWindows())
        {
            return new TargetPlatform(OperatingSystemKind.Windows, $"{arch}-pc-windows-msvc", ".obj", ".lib", ".exe");
        }

        if (System.OperatingSystem.IsLinux())
        {
            return new TargetPlatform(OperatingSystemKind.Linux, $"{arch}-unknown-linux-gnu", ".o", ".a", string.Empty);
        }

        throw new PlatformNotSupportedException(
            $"Raptor does not support {RuntimeInformation.OSDescription}. Only Windows and Linux are supported.");
    }
}

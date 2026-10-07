using Raptor.Compilation.BuildLogging;
using Raptor.Compilation.Lexing;
using System.Runtime.InteropServices;

namespace Raptor.Compilation.Meta;

public unsafe struct RaptorString
{
    public RaptorString(string str)
    {
        Length = str.Length;
        Allocator = new RaptorAllocator();
        Data = (sbyte*)Marshal.StringToHGlobalAnsi(str);
        ShouldDestroy = false;
    }

    public RaptorAllocator Allocator;
    public sbyte* Data;
    public int Length;
    public bool ShouldDestroy;

    public override string ToString()
    {
        return new string(Data);
    }
}

public unsafe struct RaptorAllocator
{
    public void* State;
    public void* Func;
}

public unsafe struct RaptorSlice<T> where T: unmanaged
{
    public T* Ptr;
    public int Length;
}

public struct RaptorList<T> where T: unmanaged
{
    public RaptorSlice<T> Arr;
    public int Count;
    public RaptorAllocator Allocator;
}

public unsafe struct RaptorStringList
{
    public RaptorList<RaptorString> Data;

    public string[] ToStringArray()
    {
        var results = new string[Data.Count];
        for (int i = 0; i < Data.Count; i++)
        {
            results[i] = Data.Arr.Ptr[i].ToString();
        }

        return results;
    }
}

public struct RaptorIncludedLibrary
{
    public RaptorString Name;

    public RaptorProjectVersion MinimumVersion;

    public RaptorProjectVersion MaximumVersion;

    public LibrarySource Source;

    public IncludedLibrary ToIncludedLibrary()
    {
        return new IncludedLibrary(
            Name.ToString(),
            MinimumVersion.ToApplicationVersion(),
            MaximumVersion.ToApplicationVersion(),
            Source);
    }
}

public enum LibrarySource
{
    Raptor = 0,
    C = 1,
}

public unsafe struct RaptorIncludedLibraryHeapArray
{
    public RaptorList<RaptorIncludedLibrary> Data;

    public IncludedLibrary[] ToIncludedLibraryArray()
    {
        var results = new IncludedLibrary[Data.Count];
        for (int i = 0; i < Data.Count; i++)
        {
            results[i] = Data.Arr.Ptr[i].ToIncludedLibrary();
        }

        return results;
    }
}

public unsafe struct RaptorAdditionalFlagHeapArray
{
    public RaptorList<RaptorAdditionalFlag> Data;

    public (string name, string value)[] ToNameValueArray()
    {
        var results = new (string name, string value)[Data.Count];
        for (int i = 0; i < Data.Count; i++)
        {
            results[i] = (Data.Arr.Ptr[i].Name.ToString(), Data.Arr.Ptr[i].Value.ToString());
        }

        return results;
    }
}

public struct RaptorProjectVersion
{
    public int Major;
    public int Minor;
    public int Patch;
    public RaptorString Description;

    public ApplicationVersion ToApplicationVersion()
    {
        return new ApplicationVersion(Major, Minor, Patch, Description.ToString());
    }
}

public struct RaptorProject
{
    public OutputType OutputType;
    public bool DebugSymbols;
    public RaptorString Name;
    public RaptorProjectVersion Version;
    public OptimisationLevel OptimisationLevel;
    public bool ExternUnsafe;
    public RaptorStringList Files;
    public RaptorIncludedLibraryHeapArray Libraries;
    public bool IsMetaProgram;
    public RaptorAdditionalFlagHeapArray AdditionalCompileFlags;
    public bool EmitIiToFile;
}

public enum RaptorBuildLogLevel
{
    Info = 0,
    Warn = 1,
    Error = 2,
}

public struct RaptorBuildLog
{
    public bool CompilerGenerated;
    public RaptorString ErrorCode;
    public RaptorString Description;
    public RaptorCodeLocation Location;
    public RaptorBuildLogLevel LogType;
}

public struct RaptorCodeLocation
{
    public RaptorCodeLocation(BuildState buildState)
    {
        File = new RaptorString(buildState.Location.File);
        Line = buildState.Location.LineNumber;
    }

    public RaptorCodeLocation(CodeLocation location)
    {
        File = new RaptorString(location.File);
        Line = location.LineNumber;
    }

    public RaptorString File;
    public int Line;
}

public struct RaptorCompileFlags
{
    public RaptorSlice<RaptorString> Flags;
    public RaptorSlice<RaptorString> Values;
}

public struct RaptorAdditionalFlag
{
    public RaptorString Name;
    public RaptorString Value;
}
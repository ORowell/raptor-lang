using Raptor.Compilation.LlvmWrappers.CLayer;
using Raptor.Compilation.Utility;

namespace Raptor.Compilation.LlvmWrappers;

public class LlvmFileRefRepo
{
    private readonly Dictionary<string, LlvmMetadataRef> _files;

    public LlvmFileRefRepo(bool debugSymbols)
    {
        _files = new Dictionary<string, LlvmMetadataRef>();
        DebugSymbols = debugSymbols;
    }

    public bool DebugSymbols { get; }

    public unsafe LlvmMetadataRef Get(string filePath, LlvmDiBuilderRef diBuilder)
    {
        if(_files.ContainsKey(filePath))
        {
            return _files[filePath];
        }

        string directory = Path.GetDirectoryName(filePath)
            ?? throw new CompilerException("An error occurred processing the file paths.");
        string fileName = Path.GetFileName(filePath);

        LlvmMetadataRef fileRef = Llvm.DiBuilderCreateFile(
            diBuilder,
            fileName.ToSbytes(),
            directory.ToSbytes());

        _files.Add(filePath, fileRef);

        return fileRef;
    }
}

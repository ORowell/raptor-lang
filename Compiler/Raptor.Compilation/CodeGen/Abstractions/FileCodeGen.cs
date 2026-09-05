using Raptor.Compilation.Modules;

namespace Raptor.Compilation.CodeGen.Abstractions;

public class FileCodeGen
{
    public FileCodeGen(ModuleContext moduleContext, ICodeGen[] ast)
    {
        ModuleContext = moduleContext;
        Ast = ast;
    }

    public ModuleContext ModuleContext { get; }

    public ICodeGen[] Ast { get; }
}

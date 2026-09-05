using Raptor.Compilation.Modules;

namespace Raptor.Compilation.Ast.Abstractions;

public class FileAst
{
    public FileAst(ModuleContext moduleContext, ITopLevelExpr[] ast)
    {
        ModuleContext = moduleContext;
        Ast = ast;
    }

    public ModuleContext ModuleContext { get; }

    public ITopLevelExpr[] Ast { get; }
}

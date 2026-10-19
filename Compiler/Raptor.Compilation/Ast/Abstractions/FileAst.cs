using Raptor.Compilation.Modules;

namespace Raptor.Compilation.Ast.Abstractions;

public record FileAst(string File, ModuleContext ModuleContext, ITopLevelExpr[] Ast);

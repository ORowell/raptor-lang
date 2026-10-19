using Raptor.Compilation.Modules;

namespace Raptor.Compilation.CodeGen.Abstractions;

public record FileCodeGen(string File, ModuleContext ModuleContext, ICodeGen[] Ast);

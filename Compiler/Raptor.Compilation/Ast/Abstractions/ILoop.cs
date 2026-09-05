using Raptor.Compilation.CodeGen;

namespace Raptor.Compilation.Ast.Abstractions;

public interface ILoop
{
    void Continue(CodeGenContext context);

    void Break(CodeGenContext context);
}

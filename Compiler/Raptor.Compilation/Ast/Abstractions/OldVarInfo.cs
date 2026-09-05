using Raptor.Compilation.Utility;

namespace Raptor.Compilation.Ast.Abstractions;

public class OldVarInfo
{
    public OldVarInfo(Possible initialised)
    {
        Initialised = initialised;
    }

    public Possible Initialised { get; }
}

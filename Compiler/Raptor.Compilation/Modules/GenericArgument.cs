using Raptor.Compilation.LlvmWrappers;

namespace Raptor.Compilation.Modules;

public class GenericArgument
{
    public GenericArgument(TypeRef type, bool forFunctionSelection = false)
    {
        Type = type;
        ForFunctionSelection = forFunctionSelection;
    }

    public TypeRef Type { get; }

    public bool ForFunctionSelection { get; }
}

using Raptor.Compilation.LlvmWrappers;

namespace Raptor.Compilation.Variables;

public class Variable
{
    public Variable()
    {
        Ptr = null;
    }

    public ValueRef? Ptr { get; set; }
}

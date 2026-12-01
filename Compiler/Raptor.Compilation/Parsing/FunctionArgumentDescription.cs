using Raptor.Compilation.Modules;

namespace Raptor.Compilation.Parsing;

public class FunctionArgumentDescription
{
    public FunctionArgumentDescription(string name, TypeDescription type, bool isVarargs)
    {
        Name = name;
        Type = type;
        IsVarargs = isVarargs;
    }

    public string Name { get; }

    public TypeDescription Type { get; }

    public bool IsVarargs { get; }

    public FunctionArgument ToFunctionArgument(ModuleContext moduleContext, GenericLookup genericLookup)
    {
        return new FunctionArgument(Name, Type.ToType(moduleContext, genericLookup));
    }
}

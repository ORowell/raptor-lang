using Raptor.Compilation.Parsing;

namespace Raptor.Compilation.Modules;

public class ConstraintFunction
{
    public ConstraintFunction(string name, TypeDescription returnType, FunctionArgumentDescription[] args)
    {
        Name = name;
        ReturnType = returnType;
        Args = args;
    }

    public string Name { get; }

    public TypeDescription ReturnType { get; }

    public FunctionArgumentDescription[] Args { get; }
}

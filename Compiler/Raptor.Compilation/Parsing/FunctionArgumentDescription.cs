using Raptor.Compilation.Ast;
using Raptor.Compilation.Modules;

namespace Raptor.Compilation.Parsing;

public class FunctionArgumentDescription
{
    public FunctionArgumentDescription(string name, TypeDescription type, bool isVarargs, IExpr? defaultValue)
    {
        Name = name;
        Type = type;
        IsVarargs = isVarargs;
        DefaultValue = defaultValue;
    }

    public string Name { get; }

    public TypeDescription Type { get; }

    public bool IsVarargs { get; }

    public IExpr? DefaultValue { get; }

    public FunctionArgument ToFunctionArgument(ModuleContext moduleContext, GenericLookup genericLookup)
    {
        return new FunctionArgument(Name, Type.ToType(moduleContext, genericLookup), DefaultValue);
    }
}

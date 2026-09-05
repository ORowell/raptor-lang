using Raptor.Compilation.Ast;

namespace Raptor.Compilation.Parsing;

public class FieldInitDescription
{
    public FieldInitDescription(string name, IExpr value)
    {
        Name = name;
        Value = value;
    }

    public string Name { get; }

    public IExpr Value { get; }
}

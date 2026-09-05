namespace Raptor.Compilation.CodeGen.Abstractions;

public class FieldInit
{
    public FieldInit(string name, ICodeGen value)
    {
        Name = name;
        Value = value;
    }

    public string Name { get; }

    public ICodeGen Value { get; }
}

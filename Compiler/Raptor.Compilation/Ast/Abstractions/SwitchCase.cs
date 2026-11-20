namespace Raptor.Compilation.Ast.Abstractions;

public record IntCase(int Value);
public record EnumCase(string Value, string[] Extracts)
{
    // Identity is the variant name only, so `case Foo(a)` is a duplicate of `case Foo`
    public virtual bool Equals(EnumCase? other) => other is not null && Value == other.Value;

    public override int GetHashCode() => Value.GetHashCode();
}

public union SwitchCase(IntCase, EnumCase);

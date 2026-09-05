namespace Raptor.Compilation.Ast.Abstractions;

public class SwitchCase
{
    private readonly int? _intVal;
    private readonly string? _enumVal;
    private readonly string[]? _extracts;

    private SwitchCase(int? intVal, string? enumVal, string[]? extracts)
    {
        _intVal = intVal;
        _enumVal = enumVal;
        _extracts = extracts;

        if (intVal != null)
        {
            SwitchCaseType = SwitchCaseType.Int;
        }
        else if (enumVal != null)
        {
            SwitchCaseType = SwitchCaseType.Enum;
        }
        else
        {
            throw new CompilerException("Unknown switch case type.");
        }
    }

    public SwitchCaseType SwitchCaseType { get; }

    public int IntVal()
    {
        return _intVal ?? throw new CompilerException("An integer value wasn't set for an integer switch case.");
    }

    public string EnumVal()
    {
        return _enumVal ?? throw new CompilerException("An enum value wasn't set for an enum switch case.");
    }

    public string[] Extracts()
    {
        return _extracts ?? throw new CompilerException("Extracts weren't set for switch case.");
    }

    public bool HasExtracts()
    {
        return _extracts != null && _extracts.Length > 0;
    }

    public override bool Equals(object? obj)
    {
        return obj is SwitchCase @case &&
               _intVal == @case._intVal &&
               _enumVal == @case._enumVal &&
               SwitchCaseType == @case.SwitchCaseType;
    }

    public override int GetHashCode()
    {
        return HashCode.Combine(_intVal, _enumVal, SwitchCaseType);
    }

    public static SwitchCase Int(int intVal)
    {
        return new SwitchCase(intVal, null, null);
    }

    public static SwitchCase Enum(string enumVal, string[] extracts)
    {
        return new SwitchCase(null, enumVal, extracts);
    }
}

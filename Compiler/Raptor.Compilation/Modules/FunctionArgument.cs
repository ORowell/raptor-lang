using Raptor.Compilation.Ast;
using Raptor.Compilation.Ast.Abstractions;
using Raptor.Compilation.LlvmWrappers;
using Raptor.Compilation.Manifests;

namespace Raptor.Compilation.Modules;

public class FunctionArgument
{
    private CompTimeAnalysisState? _defaultValue;

    public FunctionArgument(string name, TypeRef type, IExpr? defaultValue)
    {
        Name = name;
        Type = type;

        if (defaultValue != null)
        {
            _defaultValue = new NotAnalysed(defaultValue);
        }
        else
        {
            _defaultValue = null;
        }
    }

    public FunctionArgument(string name, TypeRef type, CompTimeValue? defaultValue)
    {
        Name = name;
        Type = type;

        if (defaultValue != null)
        {
            _defaultValue = new Analysed(defaultValue, true);
        }
        else
        {
            _defaultValue = null;
        }
    }

    public string Name { get; }

    public TypeRef Type { get; }

    public void Serialise(ByteWriter writer, Primitives primitives)
    {
        writer.WriteString(Name);
        Type.Serialise(writer);


        writer.WriteBool(_defaultValue != null);
        switch (_defaultValue)
        {
            case NotAnalysed notAnalysed:
                throw new CompilerException("Cannot serialise a field that has not been analysed.");
            case Analysing:
                throw new CompilerException("Cannot serialise a field that is currently being analysed.");
            case Analysed analysed:
                analysed.Value.Serialise(writer, primitives);
                break;
        }
    }

    public static FunctionArgument Deserialise(
        ByteReader reader,
        Dictionary<string, TypeRef> typeLookup,
        Primitives primitives)
    {
        string name = reader.ReadString();
        TypeRef type = TypeRef.Deserialise(reader, typeLookup, primitives);

        bool hasDefaultValue = reader.ReadBool();
        CompTimeValue? defaultValue = hasDefaultValue
            ? CompTimeValue.Deserialise(reader, typeLookup, primitives)
            : null;

        return new FunctionArgument(name, type, defaultValue);
    }
}

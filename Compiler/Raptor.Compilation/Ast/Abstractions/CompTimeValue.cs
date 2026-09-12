using Raptor.Compilation.LlvmWrappers;

namespace Raptor.Compilation.Ast.Abstractions;

public class CompTimeValue
{
    private readonly object _value;

    public CompTimeValue(object value, TypeRef type)
    {
        _value = value;
        Type = type;
    }

    public TypeRef Type { get; }

    public int AsInt(Primitives primitives)
    {
        int? value = _value as int?;
        if (Type != primitives.I32 || value == null)
        {
            throw new CompilerException($"Cannot cast compile-time value of type {Type} to int");
        }

        return value.Value;
    }

    public T As<T>() where T: struct
    {
        T? value = _value as T?;
        if (value == null)
        {
            throw new CompilerException($"Cannot cast compile-time value of type {Type} to {typeof(T).Name}");
        }

        return value.Value;
    }

    public bool AsBool(Primitives primitives)
    {
        bool? value = _value as bool?;
        if(Type != primitives.Bool || value == null)
        {
             throw new CompilerException($"Cannot cast compile-time value of type {Type} to bool");
        }

        return value.Value;
    }

    public string AsString()
    {
        string? value = _value as string;

        if (value == null)
        {
            throw new CompilerException($"Cannot cast compile-time value of type {Type} to string");
        }

        return value;
    }

    public CompTimeValue? GetField(string fieldName)
    {
        if (_value is not Dictionary<string, CompTimeValue> fields)
        {
            throw new CompilerException($"Cannot get fields from compile-time value.");
        }

        if (!fields.TryGetValue(fieldName, out CompTimeValue? fieldValue))
        {
            return null;
        }

        return fieldValue;
    }
}

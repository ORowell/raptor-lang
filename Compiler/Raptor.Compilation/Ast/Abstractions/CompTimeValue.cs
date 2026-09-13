using Raptor.Compilation.LlvmWrappers;
using Raptor.Compilation.Modules;

namespace Raptor.Compilation.Ast.Abstractions;

public class CompTimeValue
{
    private readonly object _value;
    private readonly ModuleContext _moduleContext;

    public CompTimeValue(object value, TypeRef type, ModuleContext moduleContext)
    {
        _value = value;
        Type = type;
        _moduleContext = moduleContext;
    }

    public TypeRef Type { get; }

    public T AsValueType<T>() where T: struct
    {
        T? value = _value as T?;
        if (value == null)
        {
            throw new CompilerException($"Cannot cast compile-time value of type {Type} to {typeof(T).Name}");
        }

        return value.Value;
    }

    public T AsReferenceType<T>() where T: class
    {
        T? value = _value as T;

        if (value == null)
        {
            throw new CompilerException($"Cannot cast compile-time value of type {Type} to {typeof(T).Name}");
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

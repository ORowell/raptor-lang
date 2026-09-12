using Raptor.Compilation.LlvmWrappers;
using Raptor.Compilation.LlvmWrappers.CLayer;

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

    public ValueRef AsConstInit(LlvmInfo llvmInfo)
    {
        if (Type.IsInt())
        {
            int val = AsValueType<int>();
            return ValueRef.ConstI32(val, llvmInfo);
        }
        else if (Type.IsFloat())
        {
            float val = AsValueType<float>();
            return ValueRef.ConstF32(val, llvmInfo);
        }
        else
        {
            throw new CompilerException($"Global variables of the type '{Type}' are not currently supported.");
        }
    }
}

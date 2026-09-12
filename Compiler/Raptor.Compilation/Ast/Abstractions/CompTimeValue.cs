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

    public ValueRef AsConstInit(LlvmInfo llvmInfo)
    {
        if (Type.IsInt())
        {
            return ValueRef.ConstI32(AsValueType<int>(), llvmInfo);
        }
        else if (Type.IsFloat())
        {
            return ValueRef.ConstF32(AsValueType<float>(), llvmInfo);
        }
        else if(Type == llvmInfo.Primitives.Bool)
        {
            return ValueRef.ConstBool(AsValueType<bool>(), llvmInfo);
        }

        Struct? s = _moduleContext.GetStruct(Type);
        if(s != null)
        {
            StructField[] structFields = s.Fields;

            var fields = new List<ValueRef>();
            foreach (StructField field in structFields)
            {
                ValueRef value =
                    GetField(field.Name)?.AsConstInit(llvmInfo)
                    ?? throw new CompilerException($"Field '{field.Name}' not found in compile-time value.");
                fields.Add(value);
            }

            return ValueRef.ConstAnonymousStruct(fields.ToArray(), llvmInfo);
        }

        throw new CompilerException($"Global variables of the type '{Type.DisplayString()}' are not currently supported.");
    }
}

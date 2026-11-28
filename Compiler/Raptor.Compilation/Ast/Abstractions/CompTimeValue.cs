using Raptor.Compilation.LlvmWrappers;
using Raptor.Compilation.Manifests;
using Raptor.Compilation.Modules;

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

    public ValueRef AsConstInit(LlvmInfo llvmInfo, ModuleContext moduleContext)
    {
        if (Type.IsInt())
        {
            return ValueRef.ConstI32(AsValueType<int>(), llvmInfo);
        }
        else if (Type.IsFloat())
        {
            return ValueRef.ConstF32(AsValueType<float>(), llvmInfo);
        }
        else if (Type == llvmInfo.Primitives.Bool)
        {
            return ValueRef.ConstBool(AsValueType<bool>(), llvmInfo);
        }

        Struct? s = moduleContext.GetStruct(Type);
        if (s != null)
        {
            StructField[] structFields = s.Fields;

            var fields = new List<ValueRef>();
            foreach (StructField field in structFields)
            {
                var fieldCompTime =
                    GetField(field.Name) ?? throw new CompilerException($"Field '{field.Name}' not found in compile-time value.");

                ValueRef value = fieldCompTime.AsConstInit(llvmInfo, moduleContext);
                fields.Add(value);
            }

            return ValueRef.ConstAnonymousStruct(fields.ToArray(), llvmInfo);
        }

        throw new CompilerException($"Global variables of the type '{Type.DisplayString()}' are not currently supported.");
    }

    public void Serialise(ByteWriter writer, Primitives primitives)
    {
        bool canSerialise = CanSerialise(primitives);
        writer.WriteBool(canSerialise);
        if(!canSerialise)
        {
            return;
        }

        Type.Serialise(writer);

        if (Type.IsInt())
        {
            writer.WriteInt(AsValueType<int>());
            return;
        }
        else if (Type.IsFloat())
        {
            writer.WriteInt(BitConverter.SingleToInt32Bits(AsValueType<float>()));
            return;
        }
        else if (Type == primitives.Bool)
        {
            writer.WriteBool(AsValueType<bool>());
            return;
        }

        if (_value is not Dictionary<string, CompTimeValue> fields)
        {
            throw new CompilerException($"Cannot get fields from compile-time value.");
        }

        writer.WriteInt(fields.Count);
        foreach(KeyValuePair<string, CompTimeValue> pair in fields)
        {
            writer.WriteString(pair.Key);
            pair.Value.Serialise(writer, primitives);
        }
    }

    public static CompTimeValue? Deserialise(ByteReader reader, Dictionary<string, TypeRef> typeLookup, Primitives primitives)
    {
        bool canSerialise = reader.ReadBool();
        if(!canSerialise)
        {
            return null;
        }

        TypeRef type = TypeRef.Deserialise(reader, typeLookup, primitives);

        if (type.IsInt())
        {
            int value = reader.ReadInt();
            return new CompTimeValue(value, type);
        }
        else if (type.IsFloat())
        {
            float value = BitConverter.Int32BitsToSingle(reader.ReadInt());
            return new CompTimeValue(value, type);
        }
        else if (type == primitives.Bool)
        {
            bool value = reader.ReadBool();
            return new CompTimeValue(value, type);
        }

        int fieldCount = reader.ReadInt();
        var dict = new Dictionary<string, CompTimeValue>();
        for (int i = 0; i < fieldCount; i++)
        {
            string fieldName = reader.ReadString();
            CompTimeValue fieldValue = Deserialise(reader, typeLookup, primitives)
                ?? throw new CompilerException($"Field '{fieldName}' could not be deserialised.");
            dict.Add(fieldName, fieldValue);
        }

        return new CompTimeValue(dict, type);
    }

    private bool CanSerialise(Primitives primitives)
    {
        if (Type.IsInt() || Type.IsFloat() || Type == primitives.Bool)
        {
            return true;
        }

        if (_value is not Dictionary<string, CompTimeValue> fields)
        {
            return false;
        }

        foreach (KeyValuePair<string, CompTimeValue> pair in fields)
        {
            if (!pair.Value.CanSerialise(primitives))
            {
                return false;
            }
        }

        return true;
    }
}

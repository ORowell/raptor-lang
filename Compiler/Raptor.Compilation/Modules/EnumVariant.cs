using Raptor.Compilation.LlvmWrappers;
using Raptor.Compilation.Manifests;

namespace Raptor.Compilation.Modules;

public class EnumVariant
{
    public EnumVariant(int value, StructField[] fields)
    {
        Value = value;
        Fields = fields;
    }

    public int Value { get; }

    public StructField[] Fields { get; }

    public void Serialise(ByteWriter writer, Primitives primitives)
    {
        writer.WriteInt(Value);

        writer.WriteInt(Fields.Length);
        foreach(StructField field in Fields)
        {
            field.Serialise(writer, primitives);
        }
    }

    public static EnumVariant Deserialise(
        ByteReader reader,
        Dictionary<string, TypeRef> typeLookup,
        Primitives primitives)
    {
        int value = reader.ReadInt();

        var fields = new List<StructField>();
        int fieldCount = reader.ReadInt();
        for (int i = 0; i < fieldCount; i++)
        {
            fields.Add(StructField.Deserialise(reader, typeLookup, primitives));
        }

        return new EnumVariant(value, fields.ToArray());
    }
}

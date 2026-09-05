using Raptor.Compilation.LlvmWrappers;
using Raptor.Compilation.Manifests;

namespace Raptor.Compilation.Modules;

public class StructField
{
    public StructField(string name, TypeRef type, AccessModifier access)
    {
        Name = name;
        Type = type;
        Access = access;
    }

    public string Name { get; }

    public TypeRef Type { get; }

    public AccessModifier Access { get; }

    public void Serialise(ByteWriter writer)
    {
        writer.WriteString(Name);
        Type.Serialise(writer);
        writer.WriteInt((int)Access);
    }

    public static StructField Deserialise(
        ByteReader reader,
        Dictionary<string, TypeRef> typeLookup,
        Primitives primitives)
    {
        string name = reader.ReadString();
        TypeRef type = TypeRef.Deserialise(reader, typeLookup, primitives);
        AccessModifier access = (AccessModifier)reader.ReadInt();

        return new StructField(name, type, access);
    }
}

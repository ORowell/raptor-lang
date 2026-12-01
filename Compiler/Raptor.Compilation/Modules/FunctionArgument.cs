using Raptor.Compilation.LlvmWrappers;
using Raptor.Compilation.Manifests;

namespace Raptor.Compilation.Modules;

public class FunctionArgument
{
    public FunctionArgument(string name, TypeRef type)
    {
        Name = name;
        Type = type;
    }

    public string Name { get; }

    public TypeRef Type { get; }

    public void Serialise(ByteWriter writer)
    {
        writer.WriteString(Name);
        Type.Serialise(writer);
    }

    public static FunctionArgument Deserialise(
        ByteReader reader,
        Dictionary<string, TypeRef> typeLookup,
        Primitives primitives)
    {
        string name = reader.ReadString();
        TypeRef type = TypeRef.Deserialise(reader, typeLookup, primitives);

        return new FunctionArgument(name, type);
    }
}

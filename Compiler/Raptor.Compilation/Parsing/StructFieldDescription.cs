using Raptor.Compilation.Modules;

namespace Raptor.Compilation.Parsing;

public class StructFieldDescription
{
    public StructFieldDescription(string name, TypeDescription type, AccessModifier access)
    {
        Name = name;
        Type = type;
        Access = access;
    }

    public string Name { get; }

    public TypeDescription Type { get; }

    public AccessModifier Access { get; }

    public StructField ToStructField(ModuleContext moduleContext, GenericLookup genericLookup)
    {
        return new StructField(Name, Type.ToType(moduleContext, genericLookup), Access);
    }
}

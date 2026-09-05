using Raptor.Compilation.Modules;

namespace Raptor.Compilation.Parsing;

public class EnumVariantDescription
{
    public EnumVariantDescription(int value, StructFieldDescription[] fields)
    {
        Value = value;
        Fields = fields;
    }

    public int Value { get; }

    public StructFieldDescription[] Fields { get; }

    public EnumVariant ToEnumVariant(ModuleContext moduleContext, GenericLookup genericLookup)
    {
        return new EnumVariant(Value, Fields.Select(x => x.ToStructField(moduleContext, genericLookup)).ToArray());
    }
}

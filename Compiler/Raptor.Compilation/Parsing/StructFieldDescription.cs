using Raptor.Compilation.Ast;
using Raptor.Compilation.Modules;

namespace Raptor.Compilation.Parsing;

public record StructFieldDescription(string Name, TypeDescription Type, AccessModifier Access, IExpr? DefaultValue)
{
    public StructField ToStructField(ModuleContext moduleContext, GenericLookup genericLookup)
    {
        return new StructField(Name, Type.ToType(moduleContext, genericLookup), Access, DefaultValue);
    }
}

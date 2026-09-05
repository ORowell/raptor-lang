using Raptor.Compilation.Modules;

namespace Raptor.Compilation.Parsing;

public class GenericArgumentDescription
{
    public GenericArgumentDescription(TypeDescription typeDescription)
    {
        TypeDescription = typeDescription;
    }

    public TypeDescription TypeDescription { get; }

    public GenericArgument ToGenericArgument(ModuleContext moduleContext, GenericLookup genericLookup)
    {
        return new GenericArgument(TypeDescription.ToType(moduleContext, genericLookup), genericLookup.ForDuplicateGenericFunctionCheck);
    }
}

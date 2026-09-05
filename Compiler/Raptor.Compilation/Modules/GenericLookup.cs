using Raptor.Compilation.LlvmWrappers;

namespace Raptor.Compilation.Modules;

public class GenericLookup : Dictionary<string, TypeRef>
{ 
    public GenericLookup(string sourcePackage, bool forDuplicateGenericFunctionCheck = false)
    {
        SourcePackage = sourcePackage;
        ForDuplicateGenericFunctionCheck = forDuplicateGenericFunctionCheck;
    }

    public string SourcePackage { get; }

    public bool ForDuplicateGenericFunctionCheck { get; }
}

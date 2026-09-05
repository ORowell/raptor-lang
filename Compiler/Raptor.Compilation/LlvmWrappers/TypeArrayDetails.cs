namespace Raptor.Compilation.LlvmWrappers;

public class TypeArrayDetails
{
    public TypeArrayDetails(TypeRef elementType, int count)
    {
        ElementType = elementType;
        Count = count;
    }

    public TypeRef ElementType { get; }

    public int Count { get; }
}

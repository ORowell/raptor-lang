namespace Raptor.Compilation.LlvmWrappers;

public class TypeFunctionDetails
{
    public TypeFunctionDetails(TypeRef returnType, TypeRef[] args, bool isVarArg)
    {
        ReturnType = returnType;
        Args = args;
        IsVarArg = isVarArg;
    }

    public TypeRef ReturnType { get; }

    public TypeRef[] Args { get;  }

    public bool IsVarArg { get; }
}

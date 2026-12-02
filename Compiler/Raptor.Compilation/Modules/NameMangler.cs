using Raptor.Compilation.LlvmWrappers;
using System.Text;

namespace Raptor.Compilation.Modules;

public static class NameMangler
{
    public static string MangleGeneric(string name, GenericArgument[] genericArgs)
    {
        var sb = new StringBuilder();

        sb.Append(name);
        sb.Append('$');
        sb.Append(genericArgs.Length);

        foreach(GenericArgument genericArg in genericArgs)
        {
            sb.Append('$');
            MangleTypeRef(sb, genericArg.Type);
        }

        return sb.ToString();
    }

    public static string MangleIdentifier(
        string name,
        TypeRef[] args,
        NamedFunctionArgumentTyped[] namedArgs,
        ExternSource externSource,
        ModuleName moduleName,
        bool isVarargs)
    {
        if (externSource == ExternSource.C)
        {
            return name;
        }

        var sb = new StringBuilder();

        sb.Append("__");
        sb.Append(moduleName.MangledName);
        sb.Append(name.Length);
        sb.Append(name);
        sb.Append(args.Length);

        foreach(TypeRef arg in args)
        {
            sb.Append('_');
            MangleTypeRef(sb, arg);
        }

        foreach(NamedFunctionArgumentTyped namedArg in namedArgs)
        {
            sb.Append('_');
            sb.Append(namedArg.Name.Length);
            sb.Append(namedArg.Name);
            sb.Append('~');
            MangleTypeRef(sb, namedArg.Type);
        }

        if (isVarargs)
        {
            sb.Append("_V");
        }

        return sb.ToString();
    }

    private static void MangleTypeRef(StringBuilder sb, TypeRef type)
    {
        AddMutPointerSymbols(sb, type);
        sb.Append(type.ModuleName.MangledName);
        sb.Append('_');

        string rawName = type.GetRawName();
        sb.Append(rawName.Length);
        sb.Append(rawName);
    }

    private static void AddMutPointerSymbols(StringBuilder sb, TypeRef type)
    {
        TypeRef? derefType = type.DereferenceType();
        if (derefType != null)
        {
            AddMutPointerSymbols(sb, derefType);

            if(derefType.Mut)
            {
                sb.Append('M');
            }

            sb.Append(type.IsSlice() ? 'S' : 'P');
        }
    }
}

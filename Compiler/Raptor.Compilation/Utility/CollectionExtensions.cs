using Raptor.Compilation.Ast;
using Raptor.Compilation.CodeGen;
using Raptor.Compilation.LlvmWrappers;
using Raptor.Compilation.Meta;
using System.Xml.Linq;

namespace Raptor.Compilation.Utility;

public static class CollectionExtensions
{
    public static Dictionary<U, V> Clone<U, V>(this Dictionary<U, V> orig) where U : notnull
    {
        return new Dictionary<U, V>(orig);
    }

    public static unsafe RaptorSlice<IntPtr> ToAnalysisSlice(
        this ICodeGen[] list,
        MetaAllocator allocator,
        AnalysisContext context,
        LlvmInfo llvmInfo)
    {
        TypedExpression** elements = (TypedExpression**)allocator.Alloc<IntPtr>(list.Length);
        for (int i = 0; i < list.Length; i++)
        {
            elements[i] = list[i].AsTypedExpression(context, allocator, llvmInfo);
        }

        return new RaptorSlice<IntPtr> { Ptr = (IntPtr*)elements, Length = list.Length };
    }
}

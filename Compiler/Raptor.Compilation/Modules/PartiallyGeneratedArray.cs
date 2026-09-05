using Raptor.Compilation.LlvmWrappers;
using Raptor.Compilation.LlvmWrappers.CLayer;

namespace Raptor.Compilation.Modules;

public class PartiallyGeneratedArray
{
    private readonly TypeRef _elementType;
    private readonly int _count;

    private readonly Function _indexNotMut;
    private readonly Function _indexMut;
    private readonly Function _length;

    private readonly ModuleContext _moduleContext;

    public PartiallyGeneratedArray(
        TypeRef elementType,
        int count,
        Function indexNotMut,
        Function indexMut,
        Function length,
        ModuleContext moduleContext)
    {
        _elementType = elementType;
        _count = count;
        _indexNotMut = indexNotMut;
        _indexMut = indexMut;
        _length = length;
        _moduleContext = moduleContext;
    }

    public void CodeGen(IrBuilder builder, LlvmInfo llvmInfo, StringRepo stringRepo)
    {
        CodeGenIndex(builder, llvmInfo, _indexMut, stringRepo);
        CodeGenIndex(builder, llvmInfo, _indexNotMut, stringRepo);
        CodeGenLength(builder, llvmInfo);
    }

    private void CodeGenIndex(IrBuilder builder, LlvmInfo llvmInfo, Function func, StringRepo stringRepo)
    {
        ValueRef function = func.ToLlvm(llvmInfo);
        builder.PositionBuilderAtEnd(function.AppendBasicBlock("entry"));

        ValueRef[] args = function.GetParams(func.Args.Select(x => x.Type).ToArray());

        LlvmBasicBlockRef greaterThanZeroBlock = function.AppendBasicBlock("greaterThanZero");
        LlvmBasicBlockRef errorBlock = function.AppendBasicBlock("error");
        LlvmBasicBlockRef successBlock = function.AppendBasicBlock("success");

        ValueRef thisPtr = args[1];

        // Takes in i32*
        ValueRef index = args[2].Load(builder);

        ValueRef lessThanZero = index.LessThan(builder, ValueRef.ConstI32(0, llvmInfo));
        lessThanZero.CondBranch(builder, errorBlock, greaterThanZeroBlock);

        builder.PositionBuilderAtEnd(greaterThanZeroBlock);
        ValueRef outOfRange = index.GreaterThanOrEquals(builder, ValueRef.ConstI32(_count, llvmInfo));
        outOfRange.CondBranch(builder, errorBlock, successBlock);

        builder.PositionBuilderAtEnd(errorBlock);
        Internals.CallPanicReturnPoison(
            builder,
            llvmInfo,
            args[0],
            stringRepo.Get(builder, "Index out of range"),
            func.ReturnType,
            _moduleContext.ModuleRegistry);

        builder.PositionBuilderAtEnd(successBlock);
        ValueRef dataGep = thisPtr.StructGep(builder, 0, _elementType.ArrayType(_count));
        ValueRef element = dataGep.Gep(builder, index, _elementType);
        element.Return(builder);
    }

    private void CodeGenLength(IrBuilder builder, LlvmInfo llvmInfo)
    {
        ValueRef function = _length.ToLlvm(llvmInfo);
        builder.PositionBuilderAtEnd(function.AppendBasicBlock("entry"));
        ValueRef.ConstI32(_count, llvmInfo).Return(builder);
    }
}

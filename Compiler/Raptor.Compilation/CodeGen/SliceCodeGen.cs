using Raptor.Compilation.Ast;
using Raptor.Compilation.Ast.Abstractions;
using Raptor.Compilation.BuildLogging;
using Raptor.Compilation.LlvmWrappers;
using Raptor.Compilation.LlvmWrappers.CLayer;
using Raptor.Compilation.Meta;
using Raptor.Compilation.Modules;
using Raptor.Compilation.Variables;

namespace Raptor.Compilation.CodeGen;

public class SliceCodeGen : ICodeGen
{
    private readonly ICodeGen _arr;
    private readonly ICodeGen? _start;
    private readonly ICodeGen? _end;

    private readonly Struct _arrStruct;
    private readonly TypeRef _sliceType;

    private readonly string _variableName;
    private readonly bool _arrIsPtr;
    private readonly BuildState _buildState;

    public SliceCodeGen(
        ICodeGen arr,
        ICodeGen? start,
        ICodeGen? end,
        Struct arrStruct,
        TypeRef sliceType,
        string variableName,
        bool arrIsPtr,
        BuildState buildState)
    {
        _arr = arr;
        _start = start;
        _end = end;
        _arrStruct = arrStruct;
        _sliceType = sliceType;
        _variableName = variableName;
        _arrIsPtr = arrIsPtr;
        _buildState = buildState;
    }

    public ValueRef CodeGen(CodeGenContext context)
    {
        context.Builder.EmitLocation(_buildState.Location, context.DebugScope);

        if (!context.Scope.ContainsVariable(_variableName))
        {
            context.Scope.AddVariable(_variableName, _buildState);
        }

        TypeArrayDetails arrDetails = _arrStruct.Fields[0].Type.ArrayDetails()
            ?? throw new CompilerException("Could not get array details");

        ValueRef arrPtr;
        if (!_arrIsPtr)
        {
            arrPtr = _arr.GetAddress(context)
                ?? throw new CompilerException("Failed to get address for SliceExpr");
        }
        else
        {
            arrPtr = _arr.CodeGen(context);
        }

        ValueRef alloca = _sliceType.Alloca(context.Builder, _variableName);

        if (arrDetails.Count > 0)
        {
            CodeGenNonZeroSlice(context, arrPtr, alloca, arrDetails);
        }
        else
        {
            CodeGenEmptySlice(context, alloca, arrPtr, arrDetails);
        }

        context.Scope[_variableName].Ptr = alloca;
        return alloca.Load(context.Builder);
    }

    private void CodeGenNonZeroSlice(
        CodeGenContext context,
        ValueRef arrPtr,
        ValueRef alloca,
        TypeArrayDetails arrayDetails)
    {
        ValueRef runtimeContext = Internals.ContextValueRef(context, _buildState);
        TypeRef returnType = context.ReturnType
            ?? throw new CompilerException("Return type missing for SliceExpr");

        ValueRef start = _start?.CodeGen(context)
            ?? ValueRef.ConstI32(0, context.LlvmInfo);
        ValueRef end = _end?.CodeGen(context)
            ?? ValueRef.ConstI32(arrayDetails.Count, context.LlvmInfo);

        LlvmValueRef func = context.Builder.GetInsertBlock().Parent;

        LlvmBasicBlockRef startGreaterThanOrEqualToEnd = func.AppendBasicBlock("startGreaterThanOrEqualToEnd");
        LlvmBasicBlockRef continue1 = func.AppendBasicBlock("continue1");
        ValueRef isStartGreaterThanOrEqualToEnd = start.GreaterThanOrEquals(context.Builder, end);
        isStartGreaterThanOrEqualToEnd.CondBranch(context.Builder, startGreaterThanOrEqualToEnd, continue1);

        context.Builder.PositionBuilderAtEnd(startGreaterThanOrEqualToEnd);
        Internals.CallPanicReturnPoison(
            context.Builder,
            context.LlvmInfo,
            runtimeContext,
            new StringCodeGen("Slice start was greater than or equal to end", _buildState).CodeGen(context),
            returnType,
            context.ModuleRegistry);

        context.Builder.PositionBuilderAtEnd(continue1);

        LlvmBasicBlockRef startLessThanZero = func.AppendBasicBlock("startLessThanZero");
        LlvmBasicBlockRef continue2 = func.AppendBasicBlock("continue2");
        ValueRef isStartLessThanZero = start.LessThan(context.Builder, ValueRef.ConstI32(0, context.LlvmInfo));
        isStartLessThanZero.CondBranch(context.Builder, startLessThanZero, continue2);

        context.Builder.PositionBuilderAtEnd(startLessThanZero);
        Internals.CallPanicReturnPoison(
            context.Builder,
            context.LlvmInfo,
            runtimeContext,
            new StringCodeGen("Slice start was less than zero", _buildState).CodeGen(context),
            returnType,
            context.ModuleRegistry);

        context.Builder.PositionBuilderAtEnd(continue2);

        LlvmBasicBlockRef endGreaterThanLength = func.AppendBasicBlock("endGreaterThanLength");
        LlvmBasicBlockRef continue3 = func.AppendBasicBlock("continue3");
        ValueRef isEndGreaterThanLength = end.GreaterThan(context.Builder, ValueRef.ConstI32(arrayDetails.Count, context.LlvmInfo));
        isEndGreaterThanLength.CondBranch(context.Builder, endGreaterThanLength, continue3);

        context.Builder.PositionBuilderAtEnd(endGreaterThanLength);
        Internals.CallPanicReturnPoison(
            context.Builder,
            context.LlvmInfo,
            runtimeContext,
            new StringCodeGen("Slice end was greater than the length", _buildState).CodeGen(context),
            returnType,
            context.ModuleRegistry);

        context.Builder.PositionBuilderAtEnd(continue3);

        ValueRef sliceDataPtr = alloca.StructGep(context.Builder, 0, arrayDetails.ElementType.PointerType());
        ValueRef arrDataPtr = arrPtr.StructGep(context.Builder, 0, arrayDetails.ElementType);

        ValueRef arrDataOffset = arrDataPtr.Gep(context.Builder, start, arrayDetails.ElementType);
        sliceDataPtr.Store(context.Builder, arrDataOffset);

        ValueRef lengthGep = alloca.StructGep(context.Builder, 1, context.Primitives.I32);
        lengthGep.Store(context.Builder, end.Subtract(context.Builder, start));
    }

    private void CodeGenEmptySlice(
        CodeGenContext context,
        ValueRef alloca,
        ValueRef arrPtr,
        TypeArrayDetails arrayDetails)
    {
        ValueRef dataGepSlice = alloca.StructGep(context.Builder, 0, arrayDetails.ElementType.PointerType());
        ValueRef dataGepArr = arrPtr.StructGep(context.Builder, 0, arrayDetails.ElementType.ArrayType(arrayDetails.Count));

        dataGepSlice.Store(context.Builder, dataGepArr);

        ValueRef lengthGep = alloca.StructGep(context.Builder, 1, context.Primitives.I32);
        lengthGep.Store(context.Builder, ValueRef.ConstI32(0, context.LlvmInfo));
    }

    public ValueRef? GetAddress(CodeGenContext context)
    {
        if (!context.Scope.ContainsVariable(_variableName) || context.Scope[_variableName].Ptr == null)
        {
            CodeGen(context);
        }

        return context.Scope[_variableName].Ptr;
    }

    public TypeRef Type(AnalysisContext context)
    {
        return _sliceType;
    }

    public VariableInfo? GetVarInfo(AnalysisContext context)
    {
        // This is just to handle error scenarios, where we exit before creating the value
        if (!context.VarInfos.Contains(_variableName))
        {
            return null;
        }

        return context.VarInfos.Get(_variableName);
    }

    public CompTimeValue? AsCompTimeValue(AnalysisContext analysisContext)
    {
        throw new NotImplementedException();
    }

    public bool Returns(Primitives primitives) => false;

    public bool Branches(Primitives primitives) => false;

    public bool IsAddressable() => true;

    public unsafe TypedExpression* AsTypedExpression(AnalysisContext context, MetaAllocator allocator, LlvmInfo llvmInfo)
    {
        var expr = new TypedSliceExpr
        {
            Arr = _arr.AsTypedExpression(context, allocator, llvmInfo),
            Start = _start != null
                ? new RaptorMaybe<IntPtr>(RaptorMaybeKind.Some, (IntPtr)_start.AsTypedExpression(context, allocator, llvmInfo))
                : new RaptorMaybe<IntPtr>(RaptorMaybeKind.None, 0),
            End = _end != null
                ? new RaptorMaybe<IntPtr>(RaptorMaybeKind.Some, (IntPtr)_end.AsTypedExpression(context, allocator, llvmInfo))
                : new RaptorMaybe<IntPtr>(RaptorMaybeKind.None, 0),
            SliceType = context.Reflection.GetAnalysisType(_sliceType, context.ModuleContext, allocator, llvmInfo),
            ArrType = context.Reflection.GetAnalysisType(_arrStruct.Type, context.ModuleContext, allocator, llvmInfo),
        };

        return TypedExpression.Create(
            context,
            allocator,
            llvmInfo,
            Type(context),
            _buildState,
            expr,
            TypedExpr.TypedExprKind.Slice);
    }
}

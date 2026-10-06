using Raptor.Compilation.Ast;
using Raptor.Compilation.Ast.Abstractions;
using Raptor.Compilation.BuildLogging;
using Raptor.Compilation.LlvmWrappers;
using Raptor.Compilation.Meta;
using Raptor.Compilation.Variables;

namespace Raptor.Compilation.CodeGen;

public class SliceAccessCodeGen : ICodeGen
{
    private readonly ICodeGen _toAccess;
    private readonly ICodeGen _index;
    private readonly bool _sliceOnPointer;
    private readonly string _variableName;
    private readonly BuildState _buildState;

    public SliceAccessCodeGen(
        ICodeGen toAccess,
        ICodeGen index,
        bool sliceOnPointer,
        string sliceIndexVariableName,
        BuildState buildState)
    {
        _toAccess = toAccess;
        _index = index;
        _sliceOnPointer = sliceOnPointer;
        _variableName = sliceIndexVariableName;
        _buildState = buildState;
    }

    public ValueRef CodeGen(CodeGenContext context)
    {
        context.Builder.EmitLocation(_buildState.Location, context.DebugScope);

        ValueRef runtimeContext = Internals.ContextValueRef(context, _buildState);
        ValueRef index = _index.CodeGen(context);

        ValueRef toAccess;
        if (_sliceOnPointer)
        {
            toAccess = _toAccess.CodeGen(context);
        }
        else
        {
            toAccess = _toAccess.GetAddress(context)
                ?? throw new CompilerException("Expected lhs to be addressable for slice access");
        }

        ValueRef indexPtr = Internals.IndexSlice(
            context.Builder,
            context.LlvmInfo,
            runtimeContext,
            toAccess,
            index,
            toAccess.Type.DereferenceType()?.DereferenceType()
                ?? throw new CompilerException("Slice pointer didn't have element type."),
            context.StringRepo,
            context.ModuleRegistry);

        TypeRef resultType = toAccess.Type.DereferenceType()?.DereferenceType()?.PointerType()
            ?? throw new CompilerException("Type was slice but had no elements");

        ValueRef result = indexPtr.PointerCast(context.Builder, resultType, "sliceCast", context.LlvmInfo);
        context.Scope.AddVariable(_variableName, _buildState);

        ValueRef alloca = resultType.Alloca(context.Builder, "sliceIndexAlloca");
        alloca.Store(context.Builder, result);
        context.Scope[_variableName].Ptr = alloca;

        return result;
    }

    public ValueRef? GetAddress(CodeGenContext context) => null;

    public TypeRef Type(AnalysisContext context)
    {
        TypeRef toAccessType = _toAccess.Type(context);
        if (toAccessType.IsPointer())
        {
            toAccessType = toAccessType.DereferenceType()
                ?? throw new CompilerException("Expected pointer type to have dereference type for slice access.");
        }

        return toAccessType.DereferenceType()?.PointerType()
            ?? throw new CompilerException("Type was slice but had no elements");
    }

    public VariableInfo? GetVarInfo(AnalysisContext context) => context.VarInfos.Get(_variableName);

    public CompTimeValue? AsCompTimeValue(AnalysisContext analysisContext) => null;

    public bool Returns(Primitives primitives) => false;

    public bool Branches(Primitives primitives) => false;

    public bool IsAddressable() => false;

    public unsafe TypedExpression* AsTypedExpression(AnalysisContext context, MetaAllocator allocator, LlvmInfo llvmInfo)
    {
        var expr = new TypedSliceAccessExpr
        {
            Slice = _toAccess.AsTypedExpression(context, allocator, llvmInfo),
            Index = _index.AsTypedExpression(context, allocator, llvmInfo),
        };

        return TypedExpression.Create(
            context,
            allocator,
            llvmInfo,
            Type(context),
            _buildState,
            expr,
            TypedExpr.TypedExprKind.SliceAccess);
    }
}

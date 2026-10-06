using Raptor.Compilation.Ast;
using Raptor.Compilation.Ast.Abstractions;
using Raptor.Compilation.BuildLogging;
using Raptor.Compilation.LlvmWrappers;
using Raptor.Compilation.Meta;
using Raptor.Compilation.Variables;

namespace Raptor.Compilation.CodeGen;

public class UnsafeCodeGen : ICodeGen
{
    private readonly ICodeGen _body;
    private readonly UnsafeFlag _flags;
    private readonly BuildState _buildState;

    public UnsafeCodeGen(ICodeGen body, UnsafeFlag flags, BuildState buildState)
    {
        _body = body;
        _flags = flags;
        _buildState = buildState;
    }

    public ValueRef CodeGen(CodeGenContext context)
    {
        return _body.CodeGen(context);
    }

    public ValueRef? GetAddress(CodeGenContext context) => null;

    public TypeRef Type(AnalysisContext context) => context.Primitives.Void;

    public VariableInfo? GetVarInfo(AnalysisContext context) => null;

    public CompTimeValue? AsCompTimeValue(AnalysisContext analysisContext) => null;

    public bool Returns(Primitives primitives) => _body.Returns(primitives);

    public bool Branches(Primitives primitives) => _body.Branches(primitives);

    public bool IsAddressable() => false;

    public unsafe TypedExpression* AsTypedExpression(AnalysisContext context, MetaAllocator allocator, LlvmInfo llvmInfo)
    {
        UnsafeFlag[] setFlags = Enum.GetValues<UnsafeFlag>()
            .Where(x => x != UnsafeFlag.None && _flags.HasFlag(x))
            .ToArray();

        UnsafeFlag* flagsPtr = allocator.Alloc<UnsafeFlag>(setFlags.Length);
        for (int i = 0; i < setFlags.Length; i++)
        {
            flagsPtr[i] = setFlags[i];
        }

        TypedExpression** bodyPtr = (TypedExpression**)allocator.Alloc<IntPtr>(1);
        bodyPtr[0] = _body.AsTypedExpression(context, allocator, llvmInfo);

        var expr = new TypedUnsafeExpr
        {
            Flags = new RaptorSlice<UnsafeFlag> { Ptr = flagsPtr, Length = setFlags.Length },
            Body = new RaptorSlice<IntPtr> { Ptr = (IntPtr*)bodyPtr, Length = 1 },
        };

        return TypedExpression.Create(
            context,
            allocator,
            llvmInfo,
            Type(context),
            _buildState,
            expr,
            TypedExpr.TypedExprKind.Unsafe);
    }
}

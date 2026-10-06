using Raptor.Compilation.Ast;
using Raptor.Compilation.Ast.Abstractions;
using Raptor.Compilation.BuildLogging;
using Raptor.Compilation.LlvmWrappers;
using Raptor.Compilation.Meta;
using Raptor.Compilation.Utility;

namespace Raptor.Compilation.CodeGen.Abstractions;

public class SwitchBlockCodeGen
{
    private readonly ICodeGen[] _ast;
    private readonly BuildState _buildState;

    public SwitchBlockCodeGen(ICodeGen[] ast, BuildState buildState)
    {
        _ast = ast;
        _buildState = buildState;
    }

    public ValueRef CodeGen(CodeGenContext context)
    {
        BlockUtility.CodeGen(context, _ast, true, Branches(context.Primitives));

        return ValueRef.ConstBool(false, context.LlvmInfo);
    }

    public bool Returns(Primitives primitives) => _ast.Any(x => x.Returns(primitives));

    public bool Branches(Primitives primitives) => _ast.Any(x => x.Branches(primitives));

    public unsafe RaptorSlice<IntPtr> BodyAsTypedExpressions(AnalysisContext context, MetaAllocator allocator, LlvmInfo llvmInfo)
    {
        return _ast.ToAnalysisSlice(allocator, context, llvmInfo);
    }
}

using Raptor.Compilation.Ast;
using Raptor.Compilation.Ast.Abstractions;
using Raptor.Compilation.BuildLogging;
using Raptor.Compilation.LlvmWrappers;
using Raptor.Compilation.Variables;

namespace Raptor.Compilation.CodeGen;

public class UsingCodeGen : ICodeGen
{
    private readonly ICodeGen _newContext;
    private readonly BlockCodeGen _body;
    private readonly BuildState _buildState;

    public UsingCodeGen(ICodeGen newContext, BlockCodeGen body, BuildState buildState)
    {
        _newContext = newContext;
        _body = body;
        _buildState = buildState;
    }

    public ValueRef CodeGen(CodeGenContext context)
    {
        context.Builder.EmitLocation(_buildState.Location, context.DebugScope);
        ValueRef newContext = _newContext.CodeGen(context);

        ValueRef newContextPtr = newContext.Type.Alloca(context.Builder, "usingContextAlloca");
        newContextPtr.Store(context.Builder, newContext);

        _body.CodeGen(context, newContextPtr);

        return ValueRef.ConstBool(false, context.LlvmInfo);
    }

    public ValueRef? GetAddress(CodeGenContext context) => null;

    public TypeRef Type(AnalysisContext context) => context.Primitives.Void;

    public VariableInfo? GetVarInfo(AnalysisContext context) => null;

    public CompTimeValue? AsCompTimeValue(AnalysisContext analysisContext) => null;

    public bool Returns(Primitives primitives) => _body.Returns(primitives);

    public bool Branches(Primitives primitives) => _body.Branches(primitives);

    public bool IsAddressable() => false;
}

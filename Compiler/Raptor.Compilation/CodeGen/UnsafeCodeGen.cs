using Raptor.Compilation.Ast;
using Raptor.Compilation.Ast.Abstractions;
using Raptor.Compilation.LlvmWrappers;
using Raptor.Compilation.Variables;

namespace Raptor.Compilation.CodeGen;

public class UnsafeCodeGen : ICodeGen
{
    private readonly ICodeGen _body;

    public UnsafeCodeGen(ICodeGen body)
    {
        _body = body;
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
}

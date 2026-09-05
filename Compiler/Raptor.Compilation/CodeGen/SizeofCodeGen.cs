using Raptor.Compilation.Ast;
using Raptor.Compilation.Ast.Abstractions;
using Raptor.Compilation.LlvmWrappers;
using Raptor.Compilation.Variables;

namespace Raptor.Compilation.CodeGen;

public class SizeOfCodeGen : ICodeGen
{
    private readonly TypeRef _type;

    public SizeOfCodeGen(TypeRef type)
    {
        _type = type;
    }

    public ValueRef CodeGen(CodeGenContext context)
    {
        return ValueRef.ConstI32((int)_type.AbiSize(context.LlvmInfo), context.LlvmInfo);
    }

    public ValueRef? GetAddress(CodeGenContext context) => null;

    public TypeRef Type(AnalysisContext context) => context.Primitives.I32;

    public VariableInfo? GetVarInfo(AnalysisContext context) => null;

    public CompTimeValue? AsCompTimeValue(AnalysisContext analysisContext) => null;

    public bool Returns(Primitives primitives) => false;

    public bool Branches(Primitives primitives) => false;

    public bool IsAddressable() => false;
}

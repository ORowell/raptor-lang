using Raptor.Compilation.Ast;
using Raptor.Compilation.Ast.Abstractions;
using Raptor.Compilation.LlvmWrappers;
using Raptor.Compilation.Variables;

namespace Raptor.Compilation.CodeGen;

public class DefaultCodeGen : ICodeGen
{
    private readonly TypeRef _type;

    public DefaultCodeGen(TypeRef type)
    {
        _type = type;
    }

    public ValueRef CodeGen(CodeGenContext context)
    {
        return _type.DefaultValue(context.LlvmInfo);
    }

    public ValueRef? GetAddress(CodeGenContext context) => null;

    public TypeRef Type(AnalysisContext context) => _type;

    public VariableInfo? GetVarInfo(AnalysisContext context) => null;

    public bool Returns(Primitives primitives) => false;

    public CompTimeValue? AsCompTimeValue(AnalysisContext analysisContext) => null;

    public bool Branches(Primitives primitives) => false;

    public bool IsAddressable() => false;
}

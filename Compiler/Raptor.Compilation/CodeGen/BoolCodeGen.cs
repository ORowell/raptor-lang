using Raptor.Compilation.Ast;
using Raptor.Compilation.Ast.Abstractions;
using Raptor.Compilation.LlvmWrappers;
using Raptor.Compilation.Variables;

namespace Raptor.Compilation.CodeGen;

public class BoolCodeGen : ICodeGen
{
    private readonly bool _value;

    public BoolCodeGen(bool value)
    {
        _value = value;
    }

    public ValueRef CodeGen(CodeGenContext context)
    {
        return ValueRef.ConstBool(_value, context.LlvmInfo);
    }

    public ValueRef? GetAddress(CodeGenContext context) => null;

    public TypeRef Type(AnalysisContext context) => context.Primitives.Bool;

    public VariableInfo? GetVarInfo(AnalysisContext context) => null;

    public CompTimeValue? AsCompTimeValue(AnalysisContext analysisContext)
    {
        return new CompTimeValue(_value, analysisContext.Primitives.Bool, analysisContext.ModuleContext);
    }

    public bool Returns(Primitives primitives) => false;

    public bool Branches(Primitives primitives) => false;

    public bool IsAddressable() => false;
}

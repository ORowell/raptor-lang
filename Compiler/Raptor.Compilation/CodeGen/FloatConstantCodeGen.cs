using Raptor.Compilation.Ast;
using Raptor.Compilation.Ast.Abstractions;
using Raptor.Compilation.LlvmWrappers;
using Raptor.Compilation.Variables;

namespace Raptor.Compilation.CodeGen;

public class FloatConstantCodeGen : ICodeGen
{
    private readonly float _value;

    public FloatConstantCodeGen(float value)
    {
        _value = value;
    }

    public ValueRef CodeGen(CodeGenContext context)
    {
        return ValueRef.ConstF32(_value, context.LlvmInfo);
    }

    public ValueRef? GetAddress(CodeGenContext context) => null;

    public TypeRef Type(AnalysisContext context) => context.ModuleContext.F32;

    public VariableInfo? GetVarInfo(AnalysisContext context) => null;

    public CompTimeValue? AsCompTimeValue(AnalysisContext context)
    {
        return new CompTimeValue(_value, Type(context), context.ModuleContext);
    }

    public bool Returns(Primitives primitives) => false;

    public bool Branches(Primitives primitives) => false;

    public bool IsAddressable() => false;
}

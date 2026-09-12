using Raptor.Compilation.Ast;
using Raptor.Compilation.Ast.Abstractions;
using Raptor.Compilation.LlvmWrappers;
using Raptor.Compilation.Variables;

namespace Raptor.Compilation.CodeGen;

public class StringCodeGen : ICodeGen
{
    private readonly string _str;

    public StringCodeGen(string str)
    {
        _str = str;
    }

    public ValueRef CodeGen(CodeGenContext context)
    {
        return context.StringRepo.Get(context.Builder, _str);
    }

    public ValueRef? GetAddress(CodeGenContext context) => null;

    public TypeRef Type(AnalysisContext context)
    {
        return context.ModuleContext.StringType();
    }

    public VariableInfo? GetVarInfo(AnalysisContext context) => null;

    public CompTimeValue? AsCompTimeValue(AnalysisContext analysisContext)
    {
        return new CompTimeValue(_str, analysisContext.ModuleContext.StringType(), analysisContext.ModuleContext);
    }

    public bool Returns(Primitives primitives) => false;

    public bool Branches(Primitives primitives) => false;

    public bool IsAddressable() => false;
}

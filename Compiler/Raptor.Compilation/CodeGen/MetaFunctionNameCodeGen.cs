using Raptor.Compilation.Ast;
using Raptor.Compilation.Ast.Abstractions;
using Raptor.Compilation.LlvmWrappers;
using Raptor.Compilation.Variables;

namespace Raptor.Compilation.CodeGen;

public class MetaFunctionNameCodeGen : ICodeGen
{
    public ValueRef CodeGen(CodeGenContext context)
    {
        string name = context.Function ?? throw new CompilerException("Called #function outside a function");

        return context.StringRepo.Get(context.Builder, name);
    }

    public ValueRef? GetAddress(CodeGenContext context) => null;

    public TypeRef Type(AnalysisContext context) => context.ModuleContext.StringType();

    public VariableInfo? GetVarInfo(AnalysisContext context) => null;

    public CompTimeValue? AsCompTimeValue(AnalysisContext analysisContext) => null;

    public bool Returns(Primitives primitives) => false;

    public bool Branches(Primitives primitives) => false;

    public bool IsAddressable() => false;
}

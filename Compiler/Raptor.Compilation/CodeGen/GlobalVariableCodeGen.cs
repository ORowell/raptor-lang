using Raptor.Compilation.Ast;
using Raptor.Compilation.Ast.Abstractions;
using Raptor.Compilation.LlvmWrappers;
using Raptor.Compilation.Modules;
using Raptor.Compilation.Variables;

namespace Raptor.Compilation.CodeGen
{
    internal class GlobalVariableCodeGen : ICodeGen
    {
        private readonly GlobalVariable _global;

        public GlobalVariableCodeGen(GlobalVariable global)
        {
            _global = global;
        }

        public ValueRef CodeGen(CodeGenContext context)
        {
            // Just make sure it's generated at least once
            _global.ToLlvm(context.LlvmInfo, context.ModuleContext);

            return ValueRef.ConstBool(false, context.LlvmInfo);
        }

        public ValueRef? GetAddress(CodeGenContext context) => null;

        public TypeRef Type(AnalysisContext context) => context.Primitives.Void;

        public VariableInfo? GetVarInfo(AnalysisContext context) => null;

        public CompTimeValue? AsCompTimeValue(AnalysisContext analysisContext) => null;

        public bool Returns(Primitives primitives) => false;

        public bool Branches(Primitives primitives) => false;

        public bool IsAddressable() => false;
    }
}

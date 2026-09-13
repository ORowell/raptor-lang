using Raptor.Compilation.Ast.Abstractions;
using Raptor.Compilation.CodeGen;
using Raptor.Compilation.LlvmWrappers;
using Raptor.Compilation.Modules;
using Raptor.Compilation.Variables;

namespace Raptor.Compilation.Ast
{
    internal class GlobalVariableUseCodeGen : ICodeGen
    {
        private readonly GlobalVariable _global;

        public GlobalVariableUseCodeGen(GlobalVariable global)
        {
            _global = global;
        }

        public ValueRef CodeGen(CodeGenContext context)
        {
            return _global.ToLlvm(context.LlvmInfo, context.ModuleContext).Load(context.Builder);
        }

        public ValueRef? GetAddress(CodeGenContext context)
        {
            return _global.ToLlvm(context.LlvmInfo, context.ModuleContext);
        }

        public TypeRef Type(AnalysisContext context) => _global.Type;

        public VariableInfo? GetVarInfo(AnalysisContext context)
        {
            var varInfo = new VariableInfo(
                _global.Name,
                _global.Type,
                _global.ModuleName,
                context.ModuleRegistry,
                UnsafeFlag.None);

            return varInfo.MarkInitialised();
        }

        public CompTimeValue? AsCompTimeValue(AnalysisContext analysisContext) => null;

        public bool Returns(Primitives primitives) => false;

        public bool Branches(Primitives primitives) => false;

        public bool IsAddressable() => true;
    }
}

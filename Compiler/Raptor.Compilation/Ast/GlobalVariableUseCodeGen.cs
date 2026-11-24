using Raptor.Compilation.Ast.Abstractions;
using Raptor.Compilation.BuildLogging;
using Raptor.Compilation.CodeGen;
using Raptor.Compilation.LlvmWrappers;
using Raptor.Compilation.Meta;
using Raptor.Compilation.Modules;
using Raptor.Compilation.Variables;

namespace Raptor.Compilation.Ast
{
    internal class GlobalVariableUseCodeGen : ICodeGen
    {
        private readonly GlobalVariable _global;
        private readonly BuildState _buildState;

        public GlobalVariableUseCodeGen(GlobalVariable global, BuildState buildState)
        {
            _global = global;
            _buildState = buildState;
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

        public CompTimeValue? AsCompTimeValue(AnalysisContext analysisContext) => _global.AsCompTimeValue(analysisContext, _buildState);

        public bool Returns(Primitives primitives) => false;

        public bool Branches(Primitives primitives) => false;

        public bool IsAddressable() => true;

        public unsafe TypedExpression* AsTypedExpression(AnalysisContext context, MetaAllocator allocator, LlvmInfo llvmInfo)
        {
            var expr = new TypedGlobalVariableExpr
            {
                Name = new RaptorString(_global.Name),
                Type = context.Reflection.GetAnalysisType(_global.Type, context.ModuleContext, allocator, llvmInfo),
                AccessModifier = _global.Access,
            };

            return TypedExpression.Create(
                context,
                allocator,
                llvmInfo,
                Type(context),
                _buildState,
                expr,
                TypedExpr.TypedExprKind.GlobalVariable);
        }
    }
}

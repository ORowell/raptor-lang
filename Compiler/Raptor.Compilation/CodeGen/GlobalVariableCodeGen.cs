using Raptor.Compilation.Ast;
using Raptor.Compilation.Ast.Abstractions;
using Raptor.Compilation.BuildLogging;
using Raptor.Compilation.LlvmWrappers;
using Raptor.Compilation.Meta;
using Raptor.Compilation.Modules;
using Raptor.Compilation.Variables;

namespace Raptor.Compilation.CodeGen
{
    internal class GlobalVariableCodeGen : ICodeGen
    {
        private readonly GlobalVariable _global;
        private readonly BuildState _buildState;

        public GlobalVariableCodeGen(GlobalVariable global, BuildState buildState)
        {
            _global = global;
            _buildState = buildState;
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

        public CompTimeValue? AsCompTimeValue(AnalysisContext analysisContext) => _global.AsCompTimeValue(analysisContext, _buildState);

        public bool Returns(Primitives primitives) => false;

        public bool Branches(Primitives primitives) => false;

        public bool IsAddressable() => false;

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

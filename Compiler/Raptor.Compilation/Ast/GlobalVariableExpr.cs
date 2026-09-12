using Raptor.Compilation.Ast.Abstractions;
using Raptor.Compilation.BuildLogging;
using Raptor.Compilation.CodeGen;
using Raptor.Compilation.LlvmWrappers;
using Raptor.Compilation.Modules;
using Raptor.Compilation.Parsing;

namespace Raptor.Compilation.Ast
{
    public class GlobalVariableExpr : ITopLevelExpr
    {
        private readonly string _name;
        private readonly TypeDescription _type;
        private readonly AccessModifier _access;
        private readonly IExpr _init;

        private readonly BuildState _buildState;

        public GlobalVariableExpr(
            string name,
            TypeDescription type,
            AccessModifier access,
            IExpr init,
            BuildState buildState)
        {
            _name = name;
            _type = type;
            _access = access;
            _init = init;
            _buildState = buildState;
        }

        public ICodeGen Analyse(AnalysisContext context, bool forStore)
        {
            TypeRef type = _type.ToType(context.ModuleContext, context.GenericLookup);
            if(type.Mut)
            {
                _buildState.Add(LogRepo.InvalidGlobalVariable, "Global variables cannot be mutable.");
                return new NoCodeGen(type);
            }

            ICodeGen init = _init.Analyse(context, false);

            if(init.Type(context) != type)
            {
                _buildState.Add(LogRepo.InvalidGlobalVariable, "Global variable initializer type does not match declared type.");
                return new NoCodeGen(type);
            }

            CompTimeValue? initConst = init.AsCompTimeValue(context);
            if(initConst == null)
            {
                _buildState.Add(LogRepo.InvalidGlobalVariable, "Global variable values must be known at compile time.");
                return new NoCodeGen(type);
            }

            GlobalVariable glob = context.ModuleContext.AddGlobalVariable(_name, type, _access, initConst, _buildState);
            return new GlobalVariableCodeGen(glob);
        }

        public void RegisterTypes(ModuleContext moduleContext, GenericLookup genericLookup)
        { }

        public void ProcessDefinitions(ModuleContext moduleContext, GenericLookup genericLookup)
        { }
    }
}

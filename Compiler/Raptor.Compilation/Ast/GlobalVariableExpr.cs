using Raptor.Compilation.Ast.Abstractions;
using Raptor.Compilation.BuildLogging;
using Raptor.Compilation.CodeGen;
using Raptor.Compilation.LlvmWrappers;
using Raptor.Compilation.Modules;
using Raptor.Compilation.Parsing;
using System.Reflection.Metadata;

namespace Raptor.Compilation.Ast
{
    public class GlobalVariableExpr : ITopLevelExpr
    {
        private readonly string _name;
        private readonly TypeDescription _type;
        private readonly AccessModifier _access;
        private readonly IExpr _init;

        private readonly BuildState _buildState;

        private GlobalVariable? _globalVariable;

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

        public void ProcessDefinitions(ModuleContext moduleContext, GenericLookup genericLookup)
        {
            TypeRef type = _type.ToType(moduleContext, genericLookup);

            if (type.Mut)
            {
                _buildState.Add(LogRepo.InvalidGlobalVariable, "Global variables cannot be mutable.");
                return;
            }

            _globalVariable = moduleContext.RegisterGlobalVariable(_name, type, _access, _buildState);
        }

        public ICodeGen Analyse(AnalysisContext context, bool forStore)
        {
            if(_globalVariable == null)
            {
                throw new CompilerException("Global variable wasn't created by analysis stage.");
            }

            ICodeGen init = _init.Analyse(context, false);

            if (init.Type(context) != _globalVariable.Type)
            {
                _buildState.Add(LogRepo.InvalidGlobalVariable, "Global variable initializer type does not match declared type.");
                return new NoCodeGen(_globalVariable.Type);
            }

            CompTimeValue? initConst = init.AsCompTimeValue(context);
            if(initConst == null)
            {
                _buildState.Add(LogRepo.InvalidGlobalVariable, "Global variable values must be known at compile time.");
                return new NoCodeGen(_globalVariable.Type);
            }

            _globalVariable.SetInit(initConst);
            return new GlobalVariableCodeGen(_globalVariable);
        }

        public void RegisterTypes(ModuleContext moduleContext, GenericLookup genericLookup)
        { }
    }
}

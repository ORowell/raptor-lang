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
        private readonly OutputType _outputType;
        private readonly string _sourcePackage;

        private GlobalVariable? _globalVariable;

        public GlobalVariableExpr(
            string name,
            TypeDescription type,
            AccessModifier access,
            IExpr init,
            BuildState buildState,
            OutputType outputType,
            string sourcePackage)
        {
            _name = name;
            _type = type;
            _access = access;
            _init = init;
            _buildState = buildState;
            _outputType = outputType;
            _sourcePackage = sourcePackage;
        }

        public void ProcessDefinitions(ModuleContext moduleContext, GenericLookup genericLookup)
        {
            TypeRef type = _type.ToType(moduleContext, genericLookup);

            if (type.Mut)
            {
                _buildState.Add(LogRepo.InvalidGlobalVariable, "Global variables cannot be mutable.");
                return;
            }

            if(_access == AccessModifier.Export && _outputType == OutputType.Exe)
            {
                _buildState.Add(LogRepo.InvalidGlobalVariable, "Cannot use 'export' outside library.");
                return;
            }

            if (_access == AccessModifier.Export)
            {
                TypeRef argBase = type.BaseType();
                Struct? argStruct = moduleContext.GetStruct(argBase);
                if (argStruct != null && !argStruct.Export)
                {
                    _buildState.Add(
                        LogRepo.ExportedGlobalVariableRequiresExportedType,
                        $"Can not export global variable '{_name}' as the type '{argStruct.Name}' is not exported.");
                    return;
                }
            }

            _globalVariable = moduleContext.RegisterGlobalVariable(
                _name,
                type,
                _access,
                _buildState,
                false,
                _sourcePackage);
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
            return new GlobalVariableCodeGen(_globalVariable, _buildState);
        }

        public void RegisterTypes(ModuleContext moduleContext, GenericLookup genericLookup)
        { }
    }
}

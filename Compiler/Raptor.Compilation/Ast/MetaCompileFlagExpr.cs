using Raptor.Compilation.Ast.Abstractions;
using Raptor.Compilation.BuildLogging;
using Raptor.Compilation.CodeGen;
using Raptor.Compilation.LlvmWrappers;

namespace Raptor.Compilation.Ast
{
    public class MetaCompileFlagExpr : IExpr
    {
        private readonly IExpr _name;
        private readonly IExpr _default;

        private readonly BuildState _buildState;
        private readonly CompileOptions _compileOptions;

        public MetaCompileFlagExpr(IExpr name, IExpr @default, BuildState buildState, CompileOptions compileOptions)
        {
            _name = name;
            _default = @default;
            _buildState = buildState;
            _compileOptions = compileOptions;
        }

        public ICodeGen Analyse(AnalysisContext context, bool forStore)
        {
            ICodeGen name = _name.Analyse(context, false);
            ICodeGen @default = _default.Analyse(context, false);

            TypeRef nameType = name.Type(context);
            if(nameType != context.ModuleContext.StringType())
            {
                _buildState.Add(LogRepo.InvalidArguments, "First argument to #compileFlag must be a string.");
            }

            CompTimeValue? nameCompTime = name.AsCompTimeValue(context);
            CompTimeValue? defaultCompTime = @default.AsCompTimeValue(context);

            if(nameCompTime == null || defaultCompTime == null)
            {
                _buildState.Add(LogRepo.InvalidArguments, "Arguments to #compileFlag must be known at compile time.");
                return new NoCodeGen(context.Primitives.Unknown);
            }

            string flagName = nameCompTime.AsReferenceType<string>();
            _compileOptions.AllFlags.TryGetValue(flagName, out string? flagValue);

            TypeRef defaultType = @default.Type(context);
            if(defaultType == context.Primitives.Bool)
            {
                if(flagValue != null)
                {
                    if (!bool.TryParse(flagValue, out bool parsedValue))
                    {
                        _buildState.Add(LogRepo.InvalidCompFlag, $"Expected compile flag to be bool, but was {flagValue}.");
                        return new NoCodeGen(context.Primitives.Unknown);
                    }

                    return new BoolCodeGen(parsedValue, _buildState);
                }
                else
                {
                    return new BoolCodeGen(defaultCompTime.AsValueType<bool>(), _buildState);
                }
            }
            else if(defaultType == context.Primitives.I32)
            {
                if (flagValue != null)
                {
                    if (!int.TryParse(flagValue, out int parsedValue))
                    {
                        _buildState.Add(LogRepo.InvalidCompFlag, $"Expected compile flag to be i32, but was {flagValue}.");
                        return new NoCodeGen(context.Primitives.Unknown);
                    }

                    return new IntegerConstantCodeGen(parsedValue, _buildState);
                }
                else
                {
                    return new IntegerConstantCodeGen(defaultCompTime.AsValueType<int>(), _buildState);
                }
            }
            else if(defaultType == context.ModuleContext.StringType())
            {
                if (flagValue != null)
                {
                    return new StringCodeGen(flagValue, _buildState);
                }
                else
                {
                    return new StringCodeGen(defaultCompTime.AsReferenceType<string>(), _buildState);
                }
            }
            else
            {
                _buildState.Add(LogRepo.InvalidArguments, "Second argument to #compileFlag must be a bool, i32, or string.");
                return new NoCodeGen(context.Primitives.Unknown);
            }
        }
    }
}

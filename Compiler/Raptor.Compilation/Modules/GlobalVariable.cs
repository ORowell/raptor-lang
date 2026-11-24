using Raptor.Compilation.Ast;
using Raptor.Compilation.Ast.Abstractions;
using Raptor.Compilation.BuildLogging;
using Raptor.Compilation.CodeGen;
using Raptor.Compilation.LlvmWrappers;
using Raptor.Compilation.LlvmWrappers.CLayer;
using Raptor.Compilation.Manifests;

namespace Raptor.Compilation.Modules
{
    public class GlobalVariable
    {
        record NotAnalysed(IExpr Init);
        record Analysing();
        record Analysed(CompTimeValue Value);

        union AnalysedState(
            NotAnalysed,
            Analysing,
            Analysed);

        private AnalysedState _analysedState;
        private ValueRef? _llvm;

        public GlobalVariable(
            string name,
            TypeRef type,
            AccessModifier access,
            bool fromLibrary,
            string sourcePackage,
            ModuleName moduleName,
            IExpr init)
        {
            Name = name;
            Type = type;
            Access = access;
            FromLibrary = fromLibrary;
            SourcePackage = sourcePackage;
            ModuleName = moduleName;
            _analysedState = new NotAnalysed(init);
        }

        public GlobalVariable(
            string name,
            TypeRef type,
            AccessModifier access,
            bool fromLibrary,
            string sourcePackage,
            ModuleName moduleName,
            CompTimeValue init)
        {
            Name = name;
            Type = type;
            Access = access;
            FromLibrary = fromLibrary;
            SourcePackage = sourcePackage;
            ModuleName = moduleName;
            _analysedState = new Analysed(init);
        }

        public string Name { get; }

        public TypeRef Type { get; }

        public AccessModifier Access { get; }

        public bool FromLibrary { get; }

        public string SourcePackage { get; }

        public ModuleName ModuleName { get; }

        public CompTimeValue AsCompTimeValue(AnalysisContext context, BuildState buildState)
        {
            switch(_analysedState)
            {
                case NotAnalysed notAnalysed:
                    return Analyse(context, notAnalysed.Init, buildState);
                case Analysing:
                    buildState.Add(LogRepo.InvalidGlobalVariable, $"Global variable '{Name}' has a circular dependency.");
                    return new CompTimeValue(false, context.Primitives.Bool);
                case Analysed analysed:
                    return analysed.Value;
                default:
                    throw new CompilerException("Unknown analysed state.");
            }
        }

        private CompTimeValue Analyse(AnalysisContext context, IExpr expr, BuildState buildState)
        {
            _analysedState = new Analysing();

            ICodeGen value = expr.Analyse(context, false);
            CompTimeValue? compTimeValue = value.AsCompTimeValue(context);
            if(compTimeValue != null)
            {
                _analysedState = new Analysed(compTimeValue);
                return compTimeValue;
            }

            buildState.Add(LogRepo.InvalidGlobalVariable, $"Global variable '{Name}' must be a compile-time constant.");

            var fakeResult = new CompTimeValue(false, context.Primitives.Bool);
            _analysedState = new Analysed(fakeResult);
            return fakeResult;
        }

        public ValueRef ToLlvm(LlvmInfo llvmInfo, ModuleContext moduleContext)
        {
            if(_llvm != null)
            {
                return _llvm;
            }

            string mangledName = NameMangler.MangleIdentifier(
                Name,
                new TypeRef[0],
                ExternSource.None,
                ModuleName,
                false);

            TypeRef type = DetermineType(llvmInfo, moduleContext);

            _llvm = type.Global(llvmInfo, mangledName);

            if(!(_analysedState is Analysed analysed))
            {
                throw new CompilerException("Global variable was passed through to code generation without analysis.");
            }

            CompTimeValue compTimeValue = analysed.Value;
            _llvm.SetInitializer(compTimeValue.AsConstInit(llvmInfo, moduleContext));

            _llvm.SetVisibility(LlvmVisibility.DefaultVisibility);
            _llvm.SetLinkage(LlvmLinkage.ExternalLinkage);

            return _llvm;
        }

        private TypeRef DetermineType(LlvmInfo llvmInfo, ModuleContext moduleContext)
        {
            if(Type.IsInt() || Type.IsFloat() || Type == llvmInfo.Primitives.Bool)
            {
                return Type;
            }

            Struct? s = moduleContext.GetStruct(Type);
            if (s != null)
            {
                return TypeRef.ImmediateAnonymousStruct(llvmInfo, s.Fields.Select(x => x.Type).ToArray(), ModuleName);
            }

            throw new CompilerException($"Global variables of the type '{Type.DisplayString()}' are not currently supported.");
        }

        public void Serialise(ByteWriter writer, Primitives primitives)
        {
            writer.WriteString(Name);
            writer.WriteString(SourcePackage);
            writer.WriteInt((int)Access);

            if(!(_analysedState is Analysed analysed))
            {
                throw new CompilerException("Global variable was passed through to library serialisation without analysis.");
            }

            analysed.Value.Serialise(writer, primitives);
        }

        public static GlobalVariable Deserialise(
            ByteReader reader,
            Dictionary<string, TypeRef> typeLookup,
            ModuleName moduleName,
            Primitives primitives)
        {
            string name = reader.ReadString();
            string sourcePackage = reader.ReadString();
            AccessModifier access = (AccessModifier)reader.ReadInt();
            CompTimeValue init = CompTimeValue.Deserialise(reader, typeLookup, primitives);

            return new GlobalVariable(name, init.Type, access, true, sourcePackage, moduleName, init);
        }
    }
}

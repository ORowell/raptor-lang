using Raptor.Compilation.Ast.Abstractions;
using Raptor.Compilation.LlvmWrappers;
using Raptor.Compilation.LlvmWrappers.CLayer;
using Raptor.Compilation.Manifests;

namespace Raptor.Compilation.Modules
{
    // TODO: this should also have SourcePackage
    public class GlobalVariable
    {
        private CompTimeValue? _init;
        private ValueRef? _llvm;

        public GlobalVariable(
            string name,
            TypeRef type,
            AccessModifier access,
            bool fromLibrary,
            string sourcePackage,
            ModuleName moduleName)
        {
            Name = name;
            Type = type;
            Access = access;
            FromLibrary = fromLibrary;
            SourcePackage = sourcePackage;
            ModuleName = moduleName;
        }

        public string Name { get; }

        public TypeRef Type { get; }

        public AccessModifier Access { get; }

        public bool FromLibrary { get; }

        public string SourcePackage { get; }

        public ModuleName ModuleName { get; }

        public void SetInit(CompTimeValue init)
        {
            _init = init;
        }

        public ValueRef ToLlvm(LlvmInfo llvmInfo)
        {
            if(_llvm != null)
            {
                return _llvm;
            }

            if(_init == null)
            {
                throw new CompilerException("Initialiser wasn't set for global variable.");
            }

            string mangledName = NameMangler.MangleIdentifier(
                Name,
                new TypeRef[0],
                ExternSource.None,
                ModuleName,
                false);

            ValueRef constInit = _init.AsConstInit(llvmInfo);
            _llvm = constInit.Type.Global(llvmInfo, mangledName);
            _llvm.SetInitializer(constInit);

            _llvm.SetVisibility(LlvmVisibility.DefaultVisibility);
            _llvm.SetLinkage(LlvmLinkage.ExternalLinkage);

            return _llvm;
        }

        public void Serialise(ByteWriter writer)
        {
            writer.WriteString(Name);
            writer.WriteString(SourcePackage);
            Type.Serialise(writer);
            writer.WriteInt((int)Access);
        }

        public static GlobalVariable Deserialise(
            ByteReader reader,
            Dictionary<string, TypeRef> typeLookup,
            ModuleName moduleName,
            Primitives primitives)
        {
            string name = reader.ReadString();
            string sourcePackage = reader.ReadString();
            TypeRef type = TypeRef.Deserialise(reader, typeLookup, primitives);
            AccessModifier access = (AccessModifier)reader.ReadInt();

            return new GlobalVariable(name, type, access, true, sourcePackage, moduleName);
        }
    }
}

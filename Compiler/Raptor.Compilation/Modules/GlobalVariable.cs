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

            if (_init != null)
            {
                ValueRef constInit = AsConstInit(_init, llvmInfo, moduleContext);
                _llvm.SetInitializer(constInit);
            }

            _llvm.SetVisibility(LlvmVisibility.DefaultVisibility);
            _llvm.SetLinkage(LlvmLinkage.ExternalLinkage);

            return _llvm;
        }

        private static ValueRef AsConstInit(CompTimeValue compTime, LlvmInfo llvmInfo, ModuleContext moduleContext)
        {
            if (compTime.Type.IsInt())
            {
                return ValueRef.ConstI32(compTime.AsValueType<int>(), llvmInfo);
            }
            else if (compTime.Type.IsFloat())
            {
                return ValueRef.ConstF32(compTime.AsValueType<float>(), llvmInfo);
            }
            else if (compTime.Type == llvmInfo.Primitives.Bool)
            {
                return ValueRef.ConstBool(compTime.AsValueType<bool>(), llvmInfo);
            }

            Struct? s = moduleContext.GetStruct(compTime.Type);
            if (s != null)
            {
                StructField[] structFields = s.Fields;

                var fields = new List<ValueRef>();
                foreach (StructField field in structFields)
                {
                    ValueRef value = AsConstInit(
                        compTime.GetField(field.Name) ?? throw new CompilerException($"Field '{field.Name}' not found in compile-time value."),
                        llvmInfo,
                        moduleContext);
                    fields.Add(value);
                }

                return ValueRef.ConstAnonymousStruct(fields.ToArray(), llvmInfo);
            }

            throw new CompilerException($"Global variables of the type '{compTime.Type.DisplayString()}' are not currently supported.");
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

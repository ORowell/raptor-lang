using Raptor.Compilation.Ast.Abstractions;
using Raptor.Compilation.LlvmWrappers;
using Raptor.Compilation.LlvmWrappers.CLayer;

namespace Raptor.Compilation.Modules
{
    public class GlobalVariable
    {
        private readonly ModuleContext _moduleContext;

        private CompTimeValue? _init;
        private ValueRef? _llvm;

        public GlobalVariable(
            string name,
            TypeRef type,
            AccessModifier access,
            ModuleContext moduleContext)
        {
            Name = name;
            Type = type;
            Access = access;
            _moduleContext = moduleContext;
        }

        public string Name { get; }

        public TypeRef Type { get; }

        public AccessModifier Access { get; }

        public ModuleName ModuleName => _moduleContext.ModuleName();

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
                _moduleContext.ModuleName(),
                false);

            ValueRef constInit = _init.AsConstInit(llvmInfo, _moduleContext);
            _llvm = constInit.Type.Global(llvmInfo, mangledName);
            _llvm.SetInitializer(constInit);

            _llvm.SetVisibility(LlvmVisibility.DefaultVisibility);
            _llvm.SetLinkage(LlvmLinkage.ExternalLinkage);

            return _llvm;
        }
    }
}

using Raptor.Compilation.Ast.Abstractions;
using Raptor.Compilation.LlvmWrappers;

namespace Raptor.Compilation.Modules
{
    public class GlobalVariable
    {
        private readonly CompTimeValue _init;
        private readonly ModuleContext _moduleContext;

        private ValueRef? _llvm;

        public GlobalVariable(
            string name,
            TypeRef type,
            AccessModifier access,
            CompTimeValue init,
            ModuleContext moduleContext)
        {
            Name = name;
            Type = type;
            Access = access;
            _init = init;
            _moduleContext = moduleContext;
        }

        public string Name { get; }

        public TypeRef Type { get; }

        public AccessModifier Access { get; }

        public ModuleName ModuleName => _moduleContext.ModuleName();

        public ValueRef ToLlvm(LlvmInfo llvmInfo)
        {
            if(_llvm != null)
            {
                return _llvm;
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

            return _llvm;
        }
    }
}

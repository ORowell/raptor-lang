using Raptor.Compilation.Ast.Abstractions;
using Raptor.Compilation.LlvmWrappers;

namespace Raptor.Compilation.Modules
{
    public class GlobalVariable
    {
        private readonly CompTimeValue _init;

        private ValueRef? _llvm;

        public GlobalVariable(string name, TypeRef type, AccessModifier access, CompTimeValue init)
        {
            Name = name;
            Type = type;
            Access = access;
            _init = init;
        }

        public string Name { get; }

        public TypeRef Type { get; }

        public AccessModifier Access { get; }

        public ValueRef ToLlvm(LlvmInfo llvmInfo)
        {
            if(_llvm != null)
            {
                return _llvm;
            }

            _llvm = Type.Global(llvmInfo, Name);
            _llvm.SetInitializer(_init.AsConstInit(llvmInfo));

            return _llvm;
        }
    }
}

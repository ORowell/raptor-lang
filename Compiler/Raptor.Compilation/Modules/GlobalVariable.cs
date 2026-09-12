using Raptor.Compilation.LlvmWrappers;

namespace Raptor.Compilation.Modules
{
    public class GlobalVariable
    {
        private ValueRef? _llvm;

        public GlobalVariable(string name, TypeRef type, AccessModifier access)
        {
            Name = name;
            Type = type;
            Access = access;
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
            return _llvm;
        }
    }
}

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

            if(Type.IsInt())
            {
                int val = _init.As<int>();
                _llvm.SetInitializer(ValueRef.ConstI32(val, llvmInfo));
            }
            else if(Type.IsFloat())
            {
                float val = _init.As<float>();
                _llvm.SetInitializer(ValueRef.ConstF32(val, llvmInfo));
            }
            else
            {
                throw new CompilerException($"Global variables of the type '{Type}' are not currently supported.");
            }

            return _llvm;
        }
    }
}

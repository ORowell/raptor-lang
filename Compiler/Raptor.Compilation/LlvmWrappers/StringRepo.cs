using Raptor.Compilation.Modules;

namespace Raptor.Compilation.LlvmWrappers;

public class StringRepo
{
    private readonly Dictionary<string, ValueRef> _globalStrings = new();
    private readonly BaseModule _baseModule;

    public StringRepo(BaseModule baseModule)
    {
        _baseModule = baseModule;
    }

    public ValueRef Get(IrBuilder builder, string str)
    {
        TypeRef stringType = _baseModule.GetString().Type;

        ValueRef globalString = GlobalString(builder, str);
        ValueRef allocator = ValueRef.ConstNull(_baseModule.GetAllocator().Type, builder.LlvmInfo);

        ValueRef[] fields =
        [
            allocator,
            globalString,
            ValueRef.ConstI32(str.Length, builder.LlvmInfo),
            ValueRef.ConstBool(false, builder.LlvmInfo)
        ];

        return ValueRef.ConstStruct(fields, stringType, builder.LlvmInfo);
    }

    private ValueRef GlobalString(IrBuilder builder, string str)
    {
        if (_globalStrings.TryGetValue(str, out ValueRef? result))
        {
            return result;
        }

        result = ValueRef.GlobalString(builder, str);
        _globalStrings.Add(str, result);
        return result;
    }
}

using Raptor.Compilation.Modules;

namespace Raptor.Compilation.LlvmWrappers;

public class StringRepo
{
    private readonly Dictionary<string, StoredString> _globalStrings = new();
    private readonly BaseModule _baseModule;

    public StringRepo(BaseModule baseModule)
    {
        _baseModule = baseModule;
    }

    public ValueRef Get(IrBuilder builder, string str)
    {
        TypeRef stringType = _baseModule.GetString().Type;

        StoredString storedString = GlobalString(builder, str);

        ValueRef allocator = ValueRef.ConstNull(_baseModule.GetAllocator().Type, builder.LlvmInfo);

        ValueRef[] fields =
        [
            allocator,
            storedString.GlobalString,
            ValueRef.ConstI32(storedString.ByteLength, builder.LlvmInfo),
            ValueRef.ConstBool(false, builder.LlvmInfo)
        ];

        return ValueRef.ConstStruct(fields, stringType, builder.LlvmInfo);
    }

    private StoredString GlobalString(IrBuilder builder, string str)
    {
        if (_globalStrings.TryGetValue(str, out StoredString result))
        {
            return result;
        }

        ValueRef globalString = ValueRef.GlobalString(builder, str, out int byteLength);
        result = new StoredString(globalString, byteLength);
        _globalStrings.Add(str, result);
        return result;
    }

    private record struct StoredString(ValueRef GlobalString, int ByteLength);
}

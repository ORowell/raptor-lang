using System.Runtime.InteropServices;

namespace Raptor.Compilation.Utility;

public static class Pointers
{
    public static unsafe sbyte* ToSbytes(this string str)
    {
        return (sbyte*)Marshal.StringToHGlobalAnsi(str);
    }
}

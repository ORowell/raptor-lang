using System.Runtime.InteropServices;
using System.Text;

namespace Raptor.Compilation.Utility;

public static class Pointers
{
    public static unsafe sbyte* ToSbytes(this string str, out int byteLength)
    {
        byte[] bytes = Encoding.UTF8.GetBytes(str);
        byteLength = bytes.Length;

        sbyte* ptr = (sbyte*)Marshal.AllocHGlobal(bytes.Length + 1);
        Marshal.Copy(bytes, 0, (IntPtr)ptr, bytes.Length);
        ((byte*)ptr)[bytes.Length] = 0;

        return ptr;
    }

    public static unsafe sbyte* ToSbytes(this string str)
    {
        return str.ToSbytes(out int _);
    }
}

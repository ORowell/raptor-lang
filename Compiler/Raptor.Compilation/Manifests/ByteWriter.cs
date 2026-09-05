namespace Raptor.Compilation.Manifests;

public class ByteWriter
{
    private const int InitialCapacity = 1024;

    private readonly bool _littleEndian;
    private readonly List<byte> _bytes;

    public ByteWriter()
    {
        _littleEndian = BitConverter.IsLittleEndian;
        _bytes = new List<byte>(InitialCapacity);
    }

    public ByteWriter(bool littleEndian)
    {
        _littleEndian = littleEndian;
        _bytes = new List<byte>(InitialCapacity);
    }

    public byte[] ToArray()
    {
        return _bytes.ToArray();
    }

    public void WriteBool(bool value)
    {
        byte b = value ? (byte)1 : (byte)0;
        _bytes.Add(b);
    }

    public void WriteInt(int value)
    {
        if (_littleEndian)
        {
            _bytes.Add((byte)(value >> 24 & 0xff));
            _bytes.Add((byte)(value >> 16 & 0xff));
            _bytes.Add((byte)(value >> 8 & 0xff));
            _bytes.Add((byte)(value & 0xff));
        }
        else
        {
            _bytes.Add((byte)(value & 0xff));
            _bytes.Add((byte)(value >> 8 & 0xff));
            _bytes.Add((byte)(value >> 16 & 0xff));
            _bytes.Add((byte)(value >> 24 & 0xff));
        }
    }

    public void WriteLong(long value)
    {
        if (_littleEndian)
        {
            _bytes.Add((byte)(value >> 56 & 0xff));
            _bytes.Add((byte)(value >> 48 & 0xff));
            _bytes.Add((byte)(value >> 40 & 0xff));
            _bytes.Add((byte)(value >> 32 & 0xff));
            _bytes.Add((byte)(value >> 24 & 0xff));
            _bytes.Add((byte)(value >> 16 & 0xff));
            _bytes.Add((byte)(value >> 8 & 0xff));
            _bytes.Add((byte)(value & 0xff));
        }
        else
        {
            _bytes.Add((byte)(value & 0xff));
            _bytes.Add((byte)(value >> 8 & 0xff));
            _bytes.Add((byte)(value >> 16 & 0xff));
            _bytes.Add((byte)(value >> 24 & 0xff));
            _bytes.Add((byte)(value >> 32 & 0xff));
            _bytes.Add((byte)(value >> 40 & 0xff));
            _bytes.Add((byte)(value >> 48 & 0xff));
            _bytes.Add((byte)(value >> 56 & 0xff));
        }
    }

    public void WriteString(string value)
    {
        WriteInt(value.Length);

        foreach (char c in value)
        {
            _bytes.Add((byte)c);
        }
    }
}

namespace Raptor.Compilation.Manifests;

public class ByteReader
{
    private readonly bool _littleEndian;
    private readonly byte[] _bytes;
    private int _counter;

    public ByteReader(byte[] bytes)
    {
        _littleEndian = BitConverter.IsLittleEndian;
        _bytes = bytes;
        _counter = 0;
    }

    public ByteReader(byte[] bytes, bool littleEndian)
    {
        _littleEndian = littleEndian;
        _bytes = bytes;
        _counter = 0;
    }

    public bool HasNext()
    {
        return _counter < _bytes.Length;
    }

    public bool ReadBool()
    {
        bool result = _bytes[_counter] != 0;
        _counter++;
        return result;
    }

    public int ReadInt()
    {
        int result;
        if (_littleEndian)
        {
            result =
                (_bytes[_counter + 0] << 24) +
                (_bytes[_counter + 1] << 16) +
                (_bytes[_counter + 2] << 8) +
                (_bytes[_counter + 3] << 0);
        }
        else
        {
            result =
                (_bytes[_counter + 3] << 24) +
                (_bytes[_counter + 2] << 16) +
                (_bytes[_counter + 1] << 8) +
                (_bytes[_counter + 0] << 0);
        }

        _counter += 4;
        return result;
    }

    public long ReadLong()
    {
        long result;
        if (_littleEndian)
        {
            result =
                ((long)_bytes[_counter + 0] << 56) +
                ((long)_bytes[_counter + 1] << 48) +
                ((long)_bytes[_counter + 2] << 40) +
                ((long)_bytes[_counter + 3] << 32) +
                ((long)_bytes[_counter + 4] << 24) +
                ((long)_bytes[_counter + 5] << 16) +
                ((long)_bytes[_counter + 6] << 8) +
                ((long)_bytes[_counter + 7] << 0);
        }
        else
        {
            result =
                ((long)_bytes[_counter + 7] << 56) +
                ((long)_bytes[_counter + 6] << 48) +
                ((long)_bytes[_counter + 5] << 40) +
                ((long)_bytes[_counter + 4] << 32) +
                ((long)_bytes[_counter + 3] << 24) +
                ((long)_bytes[_counter + 2] << 16) +
                ((long)_bytes[_counter + 1] << 8) +
                ((long)_bytes[_counter + 0] << 0);
        }

        _counter += 8;
        return result;
    }

    public string ReadString()
    {
        int length = ReadInt();

        var arr = new char[length];
        for (int i = 0; i < length; i++)
        {
            arr[i] = (char)_bytes[_counter];
            _counter++;
        }

        return new string(arr);
    }
}

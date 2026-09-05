using Raptor.Compilation.Manifests;

namespace Raptor.Tests;

[TestFixture]
public class ByteWriterTests
{
    [TestCase(true)]
    [TestCase(false)]
    public void TestBool(bool littleEndian)
    {
        var writer = new ByteWriter(littleEndian);
        writer.WriteBool(true);

        byte[] bytes = writer.ToArray();
        Assert.AreEqual(1, bytes.Length);
        Assert.AreEqual((byte)1, bytes[0]);

        writer = new ByteWriter(true);
        writer.WriteBool(false);

        bytes = writer.ToArray();
        Assert.AreEqual(1, bytes.Length);
        Assert.AreEqual((byte)0, bytes[0]);
    }

    [Test]
    public void TestIntLittleEndian()
    {
        //        2      128       16        5
        // 00000010 10000000 00010000 00000101
        int value =
            (0b00000010 << 24) +
            (0b10000000 << 16) +
            (0b00010000 << 8) +
            (0b00000101 << 0);

        var writer = new ByteWriter(true);
        writer.WriteInt(value);

        byte[] bytes = writer.ToArray();
        Assert.AreEqual(4, bytes.Length);
        Assert.AreEqual((byte)2, bytes[0]);
        Assert.AreEqual((byte)128, bytes[1]);
        Assert.AreEqual((byte)16, bytes[2]);
        Assert.AreEqual((byte)5, bytes[3]);
    }

    [Test]
    public void TestIntBigEndian()
    {
        //        2      128       16        5
        // 00000010 10000000 00010000 00000101
        int value =
            (0b00000010 << 0) +
            (0b10000000 << 8) +
            (0b00010000 << 16) +
            (0b00000101 << 24);

        var writer = new ByteWriter(false);
        writer.WriteInt(value);

        byte[] bytes = writer.ToArray();
        Assert.AreEqual(4, bytes.Length);
        Assert.AreEqual((byte)2, bytes[0]);
        Assert.AreEqual((byte)128, bytes[1]);
        Assert.AreEqual((byte)16, bytes[2]);
        Assert.AreEqual((byte)5, bytes[3]);
    }

    [Test]
    public void TestLongLittleEndian()
    {
        //        2      128       16        5       80      204      170        1
        // 00000010 10000000 00010000 00000101 01010000 11001100 10101010 00000001
        long value =
            ((long)0b00000010 << 56) +
            ((long)0b10000000 << 48) +
            ((long)0b00010000 << 40) +
            ((long)0b00000101 << 32) +
            ((long)0b01010000 << 24) +
            ((long)0b11001100 << 16) +
            ((long)0b10101010 << 8) +
            ((long)0b00000001 << 0);

        var writer = new ByteWriter(true);
        writer.WriteLong(value);

        byte[] bytes = writer.ToArray();
        Assert.AreEqual(8, bytes.Length);
        Assert.AreEqual((byte)2, bytes[0]);
        Assert.AreEqual((byte)128, bytes[1]);
        Assert.AreEqual((byte)16, bytes[2]);
        Assert.AreEqual((byte)5, bytes[3]);
        Assert.AreEqual((byte)80, bytes[4]);
        Assert.AreEqual((byte)204, bytes[5]);
        Assert.AreEqual((byte)170, bytes[6]);
        Assert.AreEqual((byte)1, bytes[7]);
    }

    [Test]
    public void TestLongBigEndian()
    {
        //        2      128       16        5       80      204      170        1
        // 00000010 10000000 00010000 00000101 01010000 11001100 10101010 00000001
        long value =
            ((long)0b00000010 << 0) +
            ((long)0b10000000 << 8) +
            ((long)0b00010000 << 16) +
            ((long)0b00000101 << 24) +
            ((long)0b01010000 << 32) +
            ((long)0b11001100 << 40) +
            ((long)0b10101010 << 48) +
            ((long)0b00000001 << 56);

        var writer = new ByteWriter(false);
        writer.WriteLong(value);

        byte[] bytes = writer.ToArray();
        Assert.AreEqual(8, bytes.Length);
        Assert.AreEqual((byte)2, bytes[0]);
        Assert.AreEqual((byte)128, bytes[1]);
        Assert.AreEqual((byte)16, bytes[2]);
        Assert.AreEqual((byte)5, bytes[3]);
        Assert.AreEqual((byte)80, bytes[4]);
        Assert.AreEqual((byte)204, bytes[5]);
        Assert.AreEqual((byte)170, bytes[6]);
        Assert.AreEqual((byte)1, bytes[7]);
    }

    [Test]
    public void TestString()
    {
        var writer = new ByteWriter(true);
        writer.WriteString("Hello!");

        byte[] bytes = writer.ToArray();
        Assert.AreEqual(10, bytes.Length);

        // Length
        Assert.AreEqual((byte)0, bytes[0]);
        Assert.AreEqual((byte)0, bytes[1]);
        Assert.AreEqual((byte)0, bytes[2]);
        Assert.AreEqual((byte)6, bytes[3]);

        // Characters
        Assert.AreEqual((byte)72, bytes[4]);
        Assert.AreEqual((byte)101, bytes[5]);
        Assert.AreEqual((byte)108, bytes[6]);
        Assert.AreEqual((byte)108, bytes[7]);
        Assert.AreEqual((byte)111, bytes[8]);
        Assert.AreEqual((byte)33, bytes[9]);
    }
}

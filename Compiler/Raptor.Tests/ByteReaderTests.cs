using Raptor.Compilation.Manifests;

namespace Raptor.Tests;

[TestFixture]
internal class ByteReaderTests
{
    [TestCase(true)]
    [TestCase(false)]
    public void TestBool(bool littleEndian)
    {
        var writer = new ByteWriter(littleEndian);
        writer.WriteBool(false);
        writer.WriteBool(true);
        writer.WriteBool(false);

        var reader = new ByteReader(writer.ToArray(), littleEndian);
        Assert.AreEqual(false, reader.ReadBool());
        Assert.AreEqual(true, reader.ReadBool());
        Assert.AreEqual(false, reader.ReadBool());
    }

    [TestCase(true)]
    [TestCase(false)]
    public void TestInt(bool littleEndian)
    {
        var writer = new ByteWriter(littleEndian);
        writer.WriteInt(100);
        writer.WriteInt(54321);
        writer.WriteInt(2100000000);

        var reader = new ByteReader(writer.ToArray(), littleEndian);
        Assert.AreEqual(100, reader.ReadInt());
        Assert.AreEqual(54321, reader.ReadInt());
        Assert.AreEqual(2100000000, reader.ReadInt());
    }

    [TestCase(true)]
    [TestCase(false)]
    public void TestLong(bool littleEndian)
    {
        var writer = new ByteWriter(littleEndian);
        writer.WriteLong(100);
        writer.WriteLong(54321);
        writer.WriteLong(2100000000);
        writer.WriteLong(10000000000);

        var reader = new ByteReader(writer.ToArray(), littleEndian);
        Assert.AreEqual(100, reader.ReadLong());
        Assert.AreEqual(54321, reader.ReadLong());
        Assert.AreEqual(2100000000, reader.ReadLong());
        Assert.AreEqual(10000000000, reader.ReadLong());
    }

    [TestCase(true)]
    [TestCase(false)]
    public void TestString(bool littleEndian)
    {
        var writer = new ByteWriter(littleEndian);
        writer.WriteString("Hello");
        writer.WriteString(" world!");

        var reader = new ByteReader(writer.ToArray(), littleEndian);
        Assert.AreEqual("Hello", reader.ReadString());
        Assert.AreEqual(" world!", reader.ReadString());
    }
}

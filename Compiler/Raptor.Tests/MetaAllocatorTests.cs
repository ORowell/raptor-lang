using Raptor.Compilation.Meta;

namespace Raptor.Tests;

internal class MetaAllocatorTests
{
    private unsafe struct MyStruct
    {
        public fixed byte Data[500_000];
    }

    [Test]
    public unsafe void Alloc()
    {
        var allocator = new MetaAllocator();
        MyStruct* ptr1 = allocator.Alloc<MyStruct>();
        MyStruct* ptr2 = allocator.Alloc<MyStruct>();
        MyStruct* ptr3 = allocator.Alloc<MyStruct>();

        Assert.AreNotEqual((nint)ptr1, (nint)ptr2);
        Assert.AreNotEqual((nint)ptr2, (nint)ptr3);

        Assert.AreEqual(sizeof(MyStruct), (byte*)ptr2 - (byte*)ptr1);
    }
}

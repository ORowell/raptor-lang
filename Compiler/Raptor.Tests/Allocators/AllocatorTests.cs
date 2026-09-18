namespace Raptor.Tests.Allocators;

[TestFixture]
public class AllocatorTests
{
    [TestCase("Alloc", "42\n")]
    [TestCase("AllocTemp", "42\n")]
    [TestCase("AllocWith", "alloc called\n42\nalloc count: 1\n")]
    [TestCase("AllocArr", "3\n1\n2\n3\n")]
    [TestCase("AllocArrTemp", "3\n1\n2\n3\n")]
    [TestCase("AllocArrWith", "alloc called\n3\n1\n2\n3\nalloc count: 1\n")]
    [TestCase("Free", "42\n")]
    [TestCase("FreeWith", "alloc called\n42\nfree called\nalloc count: 1\nfree count: 1\n")]
    [TestCase("FreeArr", "3\n1\n2\n3\n")]
    [TestCase("FreeArrWith", "alloc called\n3\n1\n2\n3\nfree called\nalloc count: 1\nfree count: 1\n")]
    [TestCase("FreeArrEmpty", "0\ndone\n")]
    [TestCase("FreeAll", "42\n")]
    [TestCase("FreeAllTemp", "42\n7\n")]
    [TestCase("FreeAllWith", "alloc called\n42\nfreeAll called\nalloc count: 1\nfreeAll count: 1\n")]
    [TestCase("Make", "42\n")]
    [TestCase("MakeTemp", "42\n")]
    [TestCase("MakeWith", "alloc called\n42\nfree called\nalloc count: 1\nfree count: 1\n")]
    [TestCase("MakeArr", "3\n1\n2\n3\n")]
    [TestCase("MakeArrTemp", "3\n1\n2\n3\n")]
    [TestCase("MakeArrWith", "alloc called\n3\n1\n2\n3\nfree called\nalloc count: 1\nfree count: 1\n")]
    [TestCase("LargeAllocTemp", "1000001\n1\n2\n")]
    [TestCase("AllocCustomGlobal", "alloc called\n42\nalloc count: 1\n")]
    [TestCase("AllocTempCustomGlobal", "alloc called\nalloc called\nalloc count: 2\n42\nalloc count: 2\n")]
    [TestCase("AllocArrCustomGlobal", "alloc called\n3\n1\n2\n3\nalloc count: 1\n")]
    [TestCase("FreeCustomGlobal", "alloc called\n42\nfree called\nalloc count: 1\nfree count: 1\n")]
    [TestCase("FreeArrCustomGlobal", "alloc called\n3\n1\n2\n3\nfree called\nalloc count: 1\nfree count: 1\n")]
    [TestCase("FreeArrEmptyCustomGlobal", "alloc called\n0\nfree called\ndone\nalloc count: 1\nfree count: 1\n")]
    [TestCase("FreeAllCustomGlobal", "alloc called\n42\nfreeAll called\nalloc count: 1\nfreeAll count: 1\n")]
    [TestCase("FreeAllTempCustomGlobal", "alloc called\nalloc called\nalloc called\nalloc count: 3\nfree called\nfree count: 1\n")]
    [TestCase("MakeCustomGlobal", "alloc called\n42\nfree called\nalloc count: 1\nfree count: 1\n")]
    [TestCase("MakeArrCustomGlobal", "alloc called\n3\n1\n2\n3\nfree called\nalloc count: 1\nfree count: 1\n")]
    public void TestResult(string file, string result)
    {
        TestRunner.TestResult([Path.Combine("Allocators/Scripts", $"{file}.raptor")], result);
    }
}

namespace Raptor.Tests.StandardLibrary;

[TestFixture]
public class StandardLibraryTests
{
    [TestCase("LinkedList", "LinkedList tests passed\n")]
    [TestCase("HashSet", "HashSet tests passed\n")]
    [TestCase("HashMap", "HashMap tests passed\n")]
    public void TestResult(string file, string result)
    {
        TestRunner.TestResult(
            [Path.Combine("StandardLibrary/Scripts", $"{file}.raptor")],
            result,
            includeStandardLibrary: true);
    }
}

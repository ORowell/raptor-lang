namespace Raptor.Tests.Maybe;

[TestFixture]
public class MaybeTests
{
    [TestCase("SomeValue", "Some: 5\n")]
    [TestCase("NoneValue", "None\n")]
    [TestCase("RequireOnSome", "10\n")]
    [TestCase("RequireOnNone", "The program panicked with message: value was None")]
    [TestCase("NoneStructType", "None\ndone\n")]
    public void TestResult(string file, string result)
    {
        TestRunner.TestResult([Path.Combine("Maybe/Scripts", $"{file}.raptor")], result);
    }
}

namespace Raptor.Tests.Result;

[TestFixture]
public class ResultTests
{
    [TestCase("OkValue", "Ok: 5\n")]
    [TestCase("ErrorValue", "Error: 7\n")]
    [TestCase("RequireOnOk", "10\n")]
    [TestCase("RequireOnError", "The program panicked with message: operation failed")]
    public void TestResult(string file, string result)
    {
        TestRunner.TestResult([Path.Combine("Result/Scripts", $"{file}.raptor")], result);
    }
}

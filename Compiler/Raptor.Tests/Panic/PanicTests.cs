namespace Raptor.Tests.Panic;

[TestFixture]
public class PanicTests
{
    [TestCase("BasicPanicHandler", "Oh dear! It appears an error happened: BasicPanicHandler")]
    [TestCase("PanicAsReturn", "Oh dear! It appears an error happened: PanicAsReturn")]
    [TestCase("PanicWithState", "Preface message: PanicWithState")]
    public void TestResult(string file, string result)
    {
        TestRunner.TestResult([Path.Combine("Panic/Scripts", $"{file}.raptor")], result);
    }
}

namespace Raptor.Tests.ConsoleHandler;

[TestFixture]
public class ConsoleHandlerTests
{
    [TestCase("CustomHandler", "hello world\ninput line\n2 writes\n")]
    [TestCase("DefaultWritePanics", "The program panicked with message: Unimplemented console writing")]
    [TestCase("DefaultReadPanics", "The program panicked with message: Unimplemented console reading")]
    public void TestResult(string file, string result)
    {
        TestRunner.TestResult([Path.Combine("ConsoleHandler/Scripts", $"{file}.raptor")], result);
    }
}

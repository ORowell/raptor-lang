using Raptor.Compilation.BuildLogging;

namespace Raptor.Tests.While;

[TestFixture]
public class WhileTests
{
    [TestCase("BasicWhile", "0, 1, 2, 3, 4, Done")]
    [TestCase("NeverEntered", "Done")]
    [TestCase("ReturnInWhile", "0")]
    [TestCase("Continue", "0124Done\n")]
    [TestCase("ContinueNested", "0124012Done\n")]
    [TestCase("Break", "012Done\n")]
    [TestCase("BreakNested", "012012Done\n")]
    public void TestResult(string file, string result)
    {
        TestRunner.TestResult([Path.Combine("While/Scripts", $"{file}.raptor")], result);
    }

    [TestCase("MaybeInitialiseNonMut", LogRepo.InvalidMutation)]
    [TestCase("MissingBraces", LogRepo.UnexpectedToken, LogRepo.UnexpectedToken)]
    [TestCase("ReturnInWhileNoReturnAfter", LogRepo.MissingReturn)]
    public void TestError(string file, params string[] errors)
    {
        TestRunner.TestErrors([Path.Combine("While/Scripts", $"{file}.raptor")], errors);
    }
}

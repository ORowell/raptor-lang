using Raptor.Compilation.BuildLogging;

namespace Raptor.Tests.For;

[TestFixture]
public class ForTests
{
    [TestCase("BreakDownwards", "543Done")]
    [TestCase("BreakUpwards", "012Done")]
    [TestCase("ChangingValue", "01234Done")]
    [TestCase("ContinueDownwards", "5431Done")]
    [TestCase("ContinueUpwards", "0124Done")]
    [TestCase("Downwards", "54321Done")]
    [TestCase("Equal", "Done")]
    [TestCase("ExpressionStartEndDownwards", "5432Done")]
    [TestCase("ExpressionStartEndUpwards", "1234Done")]
    [TestCase("ExpressionStartEndUpwardsEqual", "Done")]
    [TestCase("Return", "0")]
    [TestCase("Upwards", "01234Done")]
    [TestCase("SameLoopVariableDifferentLoops", "012024")]
    public void TestResult(string file, string result)
    {
        TestRunner.TestResult([Path.Combine("For/Scripts", $"{file}.raptor")], result);
    }

    [TestCase("EndNotI32", LogRepo.InvalidForRange)]
    [TestCase("MissingBraces", LogRepo.UnexpectedToken, LogRepo.UnexpectedToken)]
    [TestCase("ReturnNoReturnAfter", LogRepo.MissingReturn)]
    [TestCase("StartNotI32", LogRepo.InvalidForRange)]
    [TestCase("VariableInitialisedInFor", LogRepo.UsedUninitialised)]
    [TestCase("VariableNameAlreadyUsed", LogRepo.VariableAlreadyExists, LogRepo.InvalidArguments)]
    [TestCase("VariableNameAlreadyUsedWithDifferentType", LogRepo.VariableAlreadyExists, LogRepo.InvalidArguments, LogRepo.InvalidArguments)]
    public void TestError(string file, params string[] errors)
    {
        TestRunner.TestErrors([Path.Combine("For/Scripts", $"{file}.raptor")], errors);
    }
}

using Raptor.Compilation.BuildLogging;

namespace Raptor.Tests.If;

[TestFixture]
public class IfTests
{
    [TestCase("ElseIfElse", "It's not 1 or 2\nDone\n")]
    [TestCase("ElseIfFalse", "Done\n")]
    [TestCase("ElseIfTrue", "It's 2\nDone\n")]
    [TestCase("IfElseFalse", "It's not 1\nDone\n")]
    [TestCase("IfElseTrue", "It's 1\nDone\n")]
    [TestCase("IfFalse", "Done")]
    [TestCase("IfTrue", "True\nDone")]
    [TestCase("ReturnInElse", "Done")]
    [TestCase("ReturnInIf", "")]
    [TestCase("VariableInitialisedInIfAndElse", "5")]
    public void TestResult(string file, string result)
    {
        TestRunner.TestResult([Path.Combine("If/Scripts", $"{file}.raptor")], result);
    }

    [TestCase("ElseWithoutBraces", LogRepo.UnexpectedToken, LogRepo.UnexpectedToken)]
    [TestCase("IfWithoutBraces", LogRepo.UnexpectedToken, LogRepo.UnexpectedToken)]
    [TestCase("ReturnInIfAndElse", LogRepo.UnreachableCode)]
    [TestCase("VariableInitialisedInElse", LogRepo.UsedUninitialised)]
    [TestCase("VariableInitialisedInIf", LogRepo.UsedUninitialised)]
    [TestCase("MaybeInitialseNonMutIf", LogRepo.InvalidMutation)]
    [TestCase("MaybeInitialseNonMutElse", LogRepo.InvalidMutation)]
    public void TestError(string file, params string[] errors)
    {
        TestRunner.TestErrors([Path.Combine("If/Scripts", $"{file}.raptor")], errors);
    }
}

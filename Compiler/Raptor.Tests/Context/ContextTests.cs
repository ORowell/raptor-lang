using Raptor.Compilation.BuildLogging;

namespace Raptor.Tests.Context;

[TestFixture]
public class ContextTests
{
    [TestCase("Main", "test\n0.1.2-prerelease\n")]
    [TestCase("Function", "Hello\ntest\n0.1.2-prerelease\ntest\n0.1.2-prerelease\n")]
    [TestCase("Using", "test 0.1.2-prerelease\nStandardFunction 1.2.3-StandardFunction\ntest 0.1.2-prerelease\ntest 0.1.2-prerelease\nReturn 1.2.3-Return\ntest 0.1.2-prerelease\nBreak 1.2.3-Break\ntest 0.1.2-prerelease\ntest 0.1.2-prerelease\nContinue 1.2.3-Continue\ntest 0.1.2-prerelease\n")]
    [TestCase("DefaultParameter", "test 0\nCustom 7\nExplicit 7\ntest 0\n")]
    [TestCase("DefaultParameterAllocator", "alloc called\n5\nalloc count: 1\n")]
    public void TestResult(string file, string result)
    {
        TestRunner.TestResult([Path.Combine("Context/Scripts", $"{file}.raptor")], result);
    }

    [TestCase("MutateApplicationName", LogRepo.InvalidMutation)]
    [TestCase("MutateApplicationVersion", LogRepo.InvalidMutation, LogRepo.InvalidMutation, LogRepo.InvalidMutation, LogRepo.InvalidMutation, LogRepo.InvalidMutation)]
    [TestCase("UsingNonContext", LogRepo.InvalidUsingBlock)]
    [TestCase("DefaultParameterUnknownField", LogRepo.InvalidFunctionParameter, LogRepo.InvalidFunctionParameter)]
    public void TestError(string file, params string[] errors)
    {
        TestRunner.TestErrors([Path.Combine("Context/Scripts", $"{file}.raptor")], errors);
    }
}

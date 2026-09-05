namespace Raptor.Tests.Defer;

[TestFixture]
public class DeferTests
{
    [TestCase("SurroundingScopeCapture", "2\n")]
    [TestCase("DefineAndUseInsideDefer", "42\n")]
    [TestCase("MultipleReturns", "cleanup -5\n-1\ncleanup 0\n0\ncleanup 9\n1\n")]
    [TestCase("BreakAndContinuePaths", "iter 1\nbody 2\niter 2\niter 3\ndone\n")]
    [TestCase("LifoAndNestedScopes", "mid\ninner-2\ninner-1\nend\nouter-2\nouter-1\n")]
    [TestCase("NestedLoopBreakInnerOnly", "inner body 0-1\ninner defer 0-1\ninner defer 0-2\nafter inner 0\nouter defer 0\ninner body 1-1\ninner defer 1-1\ninner defer 1-2\nafter inner 1\nouter defer 1\n")]
    [TestCase("NestedLoopContinueInner", "inner body 0-1\ninner defer 0-1\ninner defer 0-2\ninner body 0-3\ninner defer 0-3\nafter inner 0\nouter defer 0\ninner body 1-1\ninner defer 1-1\ninner defer 1-2\ninner body 1-3\ninner defer 1-3\nafter inner 1\nouter defer 1\n")]
    [TestCase("DeepReturnFromNestedScope", "before return\nblock defer\nloop defer\nfn defer\nafter work\n")]
    [TestCase("LifoMutationBetweenDefers", "C 1\nB 11\nA 11\n")]
    [TestCase("SwitchCaseInteractions", "two\ncase2 defer\nafter switch\nfn defer 2\ndefault\nafter switch\nfn defer 4\nloop defer 1\nloop defer 2\nafter loop\n")]
    [TestCase("DeferredCallToFunctionWithDefer", "main body\nmain defer 2\ninner body 7\ninner defer 7\nmain defer 1\n")]
    public void TestResult(string file, string result)
    {
        TestRunner.TestResult([Path.Combine("Defer/Scripts", $"{file}.raptor")], result);
    }
}

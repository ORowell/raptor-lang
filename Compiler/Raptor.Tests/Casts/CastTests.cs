using Raptor.Compilation.BuildLogging;

namespace Raptor.Tests.Casts;

[TestFixture]
public class CastTests
{
    [TestCase("PointerCasting", "-24")]
    [TestCase("FunctionPointerCasting", "Hello, world! 5\n")]
    public void TestResult(string file, string result)
    {
        TestRunner.TestResult([Path.Combine("Casts/Scripts", $"{file}.raptor")], result);
    }

    [TestCase("CastFromBool", LogRepo.InvalidCast)]
    [TestCase("CastToBool", LogRepo.InvalidCast)]
    [TestCase("CastFromNonPrimitive", LogRepo.InvalidCast)]
    [TestCase("CastToNonPrimitive", LogRepo.InvalidCast)]
    [TestCase("NonTypeOnRhs", LogRepo.UnexpectedToken)]
    [TestCase("PointerCastingOutsideUnsafe", LogRepo.PointerCastOutsideUnsafe)]
    [TestCase("FunctionPointerCastingOutsideUnsafe", LogRepo.PointerCastOutsideUnsafe)]
    [TestCase("CastNonPtrToPtr", LogRepo.InvalidCast)]
    [TestCase("CastPtrToNonPtr", LogRepo.InvalidCast)]
    public void TestError(string file, params string[] errors)
    {
        TestRunner.TestErrors([Path.Combine("Casts/Scripts", $"{file}.raptor")], errors);
    }
}

using Raptor.Compilation.BuildLogging;

namespace Raptor.Tests.Booleans;

[TestFixture]
public class BooleanTests
{
    [TestCase("InvertBool", "true\nfalse\ntrue\nfalse\nfalse\n")]
    [TestCase("And", "true\nfalse\ntrue\ntrue\ntrue and true\nfalse\nfalse\n")]
    [TestCase("Or", "true\ntrue or false\ntrue\ntrue or true\nfalse\ntrue\nfalse or true\nfalse\nfalse\n")]
    [TestCase("LessThan", "5 < 6\n-5 < -4\n-5 < 4\n")]
    [TestCase("LessThanOrEqual", "5 <= 6\n5 <= 5\n-5 <= -5\n-5 <= -4\n-5 <= 4\n")]
    [TestCase("GreaterThan", "5 > 4\n5 > -6\n-5 > -6\n")]
    [TestCase("GreaterThanOrEqual", "5 >= 5\n5 >= 4\n5 >= -6\n-5 >= -6\n-5 >= -5\n")]
    [TestCase("Equal", "5 == 5\n-5 == -5\n0 == -0\n")]
    [TestCase("NotEqual", "5 != 6\n5 != 4\n5 != -5\n-5 != -6\n-5 != -4\n")]
    public void TestResult(string file, string result)
    {
        TestRunner.TestResult([Path.Combine("Booleans/Scripts", $"{file}.raptor")], result);
    }

    [TestCase("InvertNonBoolPrimitive", LogRepo.InvalidBinaryOperation)]
    [TestCase("InvertStruct", LogRepo.InvalidBinaryOperation)]
    [TestCase("InvertPointer", LogRepo.InvalidBinaryOperation)]
    [TestCase("AndNonBool", LogRepo.InvalidBinaryOperation, LogRepo.InvalidBinaryOperation)]
    [TestCase("OrNonBool", LogRepo.InvalidBinaryOperation, LogRepo.InvalidBinaryOperation)]
    public void TestError(string file, params string[] errors)
    {
        TestRunner.TestErrors([Path.Combine("Booleans/Scripts", $"{file}.raptor")], errors);
    }
}

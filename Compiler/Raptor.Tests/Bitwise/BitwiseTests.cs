using Raptor.Compilation.BuildLogging;

namespace Raptor.Tests.Bitwise;

[TestFixture]
public class BitwiseTests
{
    [TestCase("BitwiseAnd", "8\n36\n1\n15\n1\n")]
    [TestCase("BitwiseOr", "14\n364\n15\n12\n15\n")]
    [TestCase("BitwiseXor", "6\n328\n14\n6\n14\n")]
    [TestCase("BitwiseNot", "-13\n-301\n-10\n-10\n")]
    [TestCase("BitwiseShiftLeft", "6\n400\n36\n36\n")]
    [TestCase("BitwiseShiftRight", "6\n100\n2\n9\n")]
    public void TestResult(string file, string result)
    {
        TestRunner.TestResult([Path.Combine("Bitwise/Scripts", $"{file}.raptor")], result);
    }

    // bitAnd errors
    [TestCase("BitwiseAndMismatchedTypes", LogRepo.InvalidBitwiseOperation)]
    [TestCase("BitwiseAndFloat", LogRepo.InvalidBitwiseOperation)]
    [TestCase("BitwiseAndBool", LogRepo.InvalidBitwiseOperation)]
    // bitOr errors
    [TestCase("BitwiseOrMismatchedTypes", LogRepo.InvalidBitwiseOperation)]
    [TestCase("BitwiseOrFloat", LogRepo.InvalidBitwiseOperation)]
    // bitXor errors
    [TestCase("BitwiseXorMismatchedTypes", LogRepo.InvalidBitwiseOperation)]
    [TestCase("BitwiseXorFloat", LogRepo.InvalidBitwiseOperation)]
    // bitNot errors
    [TestCase("BitwiseNotFloat", LogRepo.InvalidBitwiseOperation)]
    [TestCase("BitwiseNotBool", LogRepo.InvalidBitwiseOperation)]
    // bitShift errors (non-integer operands)
    [TestCase("BitwiseShiftFloat", LogRepo.InvalidBitwiseOperation)]
    // bitShift errors (mismatched integer types) — currently not caught; will fail until BitwiseShiftExpr validates lhsType == rhsType
    [TestCase("BitwiseShiftLeftMismatchedTypes", LogRepo.InvalidBitwiseOperation)]
    [TestCase("BitwiseShiftRightMismatchedTypes", LogRepo.InvalidBitwiseOperation)]
    public void TestError(string file, params string[] errors)
    {
        TestRunner.TestErrors([Path.Combine("Bitwise/Scripts", $"{file}.raptor")], errors);
    }
}

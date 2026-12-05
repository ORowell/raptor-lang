using Raptor.Compilation.BuildLogging;

namespace Raptor.Tests.Numbers;

[TestFixture]
public class NumberTests
{
    [TestCase("HexLiterals", "0\n4660\n255\n11259375\n-16\n2147483647\n-2147483648\n17\n")]
    [TestCase("BinaryLiterals", "0\n18\n15\n-5\n2147483647\n8\n")]
    [TestCase("RadixEnumValues", "1\n2\n16\n")]
    [TestCase("RadixSwitchCases", "Ten\n")]
    [TestCase("RadixArraySize", "3\n4\n")]
    public void TestResult(string file, string result)
    {
        TestRunner.TestResult([Path.Combine("Numbers/Scripts", $"{file}.raptor")], result);
    }

    [TestCase("InvalidHexDigit", LogRepo.InvalidNumericValue)]
    [TestCase("InvalidBinaryDigit", LogRepo.InvalidNumericValue)]
    [TestCase("EmptyHex", LogRepo.InvalidNumericValue)]
    [TestCase("EmptyBinary", LogRepo.InvalidNumericValue)]
    [TestCase("HexOverflow", LogRepo.InvalidNumericValue)]
    [TestCase("BinaryOverflow", LogRepo.InvalidNumericValue)]
    public void TestError(string file, params string[] errors)
    {
        TestRunner.TestErrors([Path.Combine("Numbers/Scripts", $"{file}.raptor")], errors);
    }
}

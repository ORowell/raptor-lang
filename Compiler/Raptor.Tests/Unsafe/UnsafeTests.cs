using Raptor.Compilation.BuildLogging;

namespace Raptor.Tests.Unsafe;

internal class UnsafeTests
{
    [TestCase("CallUnsafeFunctionInsideUnsafe", "Running.")]
    [TestCase("MultipleUnsafeFlags", "Running.\n0\n")]
    [TestCase("UnsafeFunctionCallUnsafe", "Running.")]
    public void TestResult(string file, string result)
    {
        TestRunner.TestResult([Path.Combine("Unsafe/Scripts", $"{file}.raptor")], result);
    }

    [TestCase("CallUnsafeFunctionOutsideUnsafe", LogRepo.UseUnsafeFunctionOutsideUnsafe)]
    [TestCase("CallUnsafeFunctionWithWrongFlag", LogRepo.UseUnsafeFunctionOutsideUnsafe)]
    [TestCase("PointerCastWithWrongFlag", LogRepo.PointerCastOutsideUnsafe)]
    [TestCase("DefaultWithWrongFlag", LogRepo.DefaultOutsideUnsafe)]
    [TestCase("InvalidUnsafeFlag", LogRepo.InvalidUnsafeFlag)]
    [TestCase("UnsafeFunctionCallUnsafeOutsideUnsafe", LogRepo.UseUnsafeFunctionOutsideUnsafe, LogRepo.UseUnsafeFunctionOutsideUnsafe)]
    public void TestError(string file, params string[] errors)
    {
        TestRunner.TestErrors([Path.Combine("Unsafe/Scripts", $"{file}.raptor")], errors);
    }

    [Test]
    public void StructInternalsNotGrantedByWrongUnsafeFlag()
    {
        string dir = Path.Combine("Unsafe/Scripts", "StructInternalsWithWrongFlag");
        string file1 = Path.Combine(dir, "File1.raptor");
        string file2 = Path.Combine(dir, "File2.raptor");

        TestRunner.TestErrors([file1, file2], [LogRepo.InvalidStructInit]);
    }

    [Test]
    public void StructInternalsGrantedByCorrectUnsafeFlag()
    {
        string dir = Path.Combine("Modules/Scripts", "UnsafeStructInternals");
        string file1 = Path.Combine(dir, "File1.raptor");
        string file2 = Path.Combine(dir, "File2.raptor");

        TestRunner.TestResult([file1, file2], "6\n12\n");
    }

    [Test]
    public void ExternFunctionIsUnsafeWhenUnsafeExternEnabled()
    {
        TestRunner.TestErrors(
            [Path.Combine("Unsafe/Scripts", "ExternCallWithoutUnsafe.raptor")],
            [LogRepo.UseUnsafeFunctionOutsideUnsafe],
            unsafeExtern: true);
    }

    [Test]
    public void ExternFunctionIsNotUnsafeWhenUnsafeExternDisabled()
    {
        TestRunner.TestResult(
            [Path.Combine("Unsafe/Scripts", "ExternCallWithoutUnsafe.raptor")],
            "Running.");
    }

    [Test]
    public void WarningLoggedWhenUnsafeExternDisabled()
    {
        var logger = new StoreLogger();
        TestRunner.Compile(
            [Path.Combine("Unsafe/Scripts", "CallUnsafeFunctionOutsideUnsafe.raptor")],
            logger: logger);

        Assert.IsTrue(
            logger.StringLogs.Any(x => x.Contains("UnsafeExtern is disabled")),
            "Expected a warning about UnsafeExtern being disabled.");
    }

    [Test]
    public void NoWarningLoggedWhenUnsafeExternEnabled()
    {
        var logger = new StoreLogger();
        TestRunner.Compile(
            [Path.Combine("Unsafe/Scripts", "ExternCallWithoutUnsafe.raptor")],
            logger: logger,
            unsafeExtern: true);

        Assert.IsFalse(
            logger.StringLogs.Any(x => x.Contains("UnsafeExtern is disabled")),
            "Expected no warning about UnsafeExtern when it is enabled.");
    }
}

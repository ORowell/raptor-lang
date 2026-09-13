using Raptor.Compilation.BuildLogging;

namespace Raptor.Tests.MetaProgram;

[TestFixture]
public class MetaProgramTests
{
    [Test]
    public void MetaProgramForExe()
    {
        TestRunner.TestResult([FullPath("ForExe/Meta.raptor")], "Hello from meta\n", isMetaProgram: true);
    }

    [Test]
    public void CLibrary()
    {
        TestRunner.TestResult([FullPath("CLibrary/Meta.raptor")], "243\n", isMetaProgram: true);
    }

    [Test]
    public void MetaProgramFileSystem()
    {
        const string fileName = "MetaTestFile.something";

        try
        {
            File.Delete(fileName);
            TestRunner.TestResult([FullPath("FileSystem/Meta.raptor")], "Done", isMetaProgram: true);

            Assert.IsTrue(File.Exists(fileName), "Meta program did not create the expected file.");
        }
        finally
        {
            File.Delete(fileName);
        }
    }

    [Test]
    public void MetaProgramFromLibrary()
    {
        try
        {
            BuildLog[] libLogs = TestRunner.Compile([FullPath("FromLibrary/LibMeta.raptor")], isMetaProgram: true);
            Assert.IsEmpty(libLogs);
            TestRunner.PersistLibrary("metaLib");

            TestRunner.TestResult([FullPath("FromLibrary/ExeMeta.raptor")], "Value: 42\n", isMetaProgram: true);
        }
        finally
        {
            TidyUp();
        }
    }

    [Test]
    public void MetaProgramReturnsMetaProgram()
    {
        TestRunner.TestResult([FullPath("ReturnsMetaProgram/Outer.raptor")], "ThisIsACustomFlag", isMetaProgram: true);
    }

    [Test]
    public void MetaProgramCompileError()
    {
        TestRunner.TestErrors([FullPath("CompileError.raptor")], [LogRepo.MetaLog], isMetaProgram: true);
    }

    [Test]
    public void OnSuccessIsCalled()
    {
        string outputFile = "on_success_test.txt";
        try
        {
            TestRunner.Compile([FullPath("OnSuccess/Meta.raptor")], isMetaProgram: true);

            Assert.IsTrue(File.Exists(outputFile), "OnSuccess did not write to the output file.");
            Assert.AreEqual("success", File.ReadAllText(outputFile));
        }
        finally
        {
            File.Delete(outputFile);
            File.Delete("test.exe");
        }
    }

    [Test]
    public void OnFailureIsCalledOnLexError()
    {
        string outputFile = "on_failure_lex_test.txt";
        try
        {
            TestRunner.Compile([FullPath("OnFailureLexError/Meta.raptor")], isMetaProgram: true);

            Assert.IsTrue(File.Exists(outputFile), "OnFailure did not write to the output file.");
            string output = File.ReadAllText(outputFile);
            Assert.That(output, Does.Contain(LogRepo.UnterminatedString));
            Assert.That(output, Does.Contain("String literal was not terminated before the end of the file."));
            Assert.That(output, Does.Contain("Invalid.raptor"));
            Assert.That(output, Does.Contain(" - 2"));
        }
        finally
        {
            File.Delete(outputFile);
        }
    }

    [Test]
    public void OnFailureIsCalledOnParseError()
    {
        string outputFile = "on_failure_parse_test.txt";
        try
        {
            TestRunner.Compile([FullPath("OnFailureParseError/Meta.raptor")], isMetaProgram: true);

            Assert.IsTrue(File.Exists(outputFile), "OnFailure did not write to the output file.");
            string output = File.ReadAllText(outputFile);
            Assert.That(output, Does.Contain(LogRepo.UnexpectedToken));
            Assert.That(output, Does.Contain("Unexpected token"));
            Assert.That(output, Does.Contain("Invalid.raptor"));
            Assert.That(output, Does.Contain(" - 2"));
        }
        finally
        {
            File.Delete(outputFile);
        }
    }

    [Test]
    public void OnFailureIsCalledOnModuleError()
    {
        string outputFile = "on_failure_module_test.txt";
        try
        {
            TestRunner.Compile([FullPath("OnFailureModuleError/Meta.raptor")], isMetaProgram: true);

            Assert.IsTrue(File.Exists(outputFile), "OnFailure did not write to the output file.");
            string output = File.ReadAllText(outputFile);
            Assert.That(output, Does.Contain(LogRepo.UndeclaredModule));
            Assert.That(output, Does.Contain("Unknown module:"));
            Assert.That(output, Does.Contain("Invalid.raptor"));
            Assert.That(output, Does.Contain(" - 2"));
        }
        finally
        {
            File.Delete(outputFile);
        }
    }

    [Test]
    public void OnFailureIsCalledOnTypeRegistrationError()
    {
        string outputFile = "on_failure_type_test.txt";
        try
        {
            TestRunner.Compile([FullPath("OnFailureTypeError/Meta.raptor")], isMetaProgram: true);

            Assert.IsTrue(File.Exists(outputFile), "OnFailure did not write to the output file.");
            string output = File.ReadAllText(outputFile);
            Assert.That(output, Does.Contain(LogRepo.DuplicateType));
            Assert.That(output, Does.Contain("A type with the name"));
            Assert.That(output, Does.Contain("Invalid.raptor"));
            Assert.That(output, Does.Contain(" - 2"));
        }
        finally
        {
            File.Delete(outputFile);
        }
    }

    [Test]
    public void OnFailureIsCalledOnDefinitionProcessingError()
    {
        string outputFile = "on_failure_definition_test.txt";
        try
        {
            TestRunner.Compile([FullPath("OnFailureDefinitionError/Meta.raptor")], isMetaProgram: true);

            Assert.IsTrue(File.Exists(outputFile), "OnFailure did not write to the output file.");
            string output = File.ReadAllText(outputFile);
            Assert.That(output, Does.Contain(LogRepo.DuplicateFunction));
            Assert.That(output, Does.Contain("A function with the name"));
            Assert.That(output, Does.Contain("Invalid.raptor"));
            Assert.That(output, Does.Contain(" - 2"));
        }
        finally
        {
            File.Delete(outputFile);
        }
    }

    [Test]
    public void OnFailureIsCalledOnAnalysisError()
    {
        string outputFile = "on_failure_analysis_test.txt";
        try
        {
            TestRunner.Compile([FullPath("OnFailureAnalysisError/Meta.raptor")], isMetaProgram: true);

            Assert.IsTrue(File.Exists(outputFile), "OnFailure did not write to the output file.");
            string output = File.ReadAllText(outputFile);
            Assert.That(output, Does.Contain(LogRepo.MissingReturn));
            Assert.That(output, Does.Contain("Not all paths of function"));
            Assert.That(output, Does.Contain("Invalid.raptor"));
            Assert.That(output, Does.Contain(" - 2"));
        }
        finally
        {
            File.Delete(outputFile);
        }
    }

    [Test]
    public void OnFailureIsCalledOnEntryPointError()
    {
        string outputFile = "on_failure_entrypoint_test.txt";
        try
        {
            TestRunner.Compile([FullPath("OnFailureEntryPointError/Meta.raptor")], isMetaProgram: true);

            Assert.IsTrue(File.Exists(outputFile), "OnFailure did not write to the output file.");
            string output = File.ReadAllText(outputFile);
            Assert.That(output, Does.Contain(LogRepo.MissingEntryPoint));
            Assert.That(output, Does.Contain("Could not find entry point"));
            Assert.That(output, Does.Contain(" - 2"));
        }
        finally
        {
            File.Delete(outputFile);
        }
    }

    [Test]
    public void MissingGetProject()
    {
        TestRunner.TestErrors([FullPath("MissingGetProject.raptor")], [LogRepo.MissingEntryPoint], isMetaProgram: true);
    }

    [Test]
    public void MissingOnSuccess()
    {
        TestRunner.TestErrors([FullPath("MissingOnSuccess.raptor")], [LogRepo.MissingEntryPoint], isMetaProgram: true);
    }

    [Test]
    public void MissingOnFailure()
    {
        TestRunner.TestErrors([FullPath("MissingOnFailure.raptor")], [LogRepo.MissingEntryPoint], isMetaProgram: true);
    }

    [Test]
    public void CompileFlagString()
    {
        TestRunner.TestResult([FullPath("CompileFlagString/Meta.raptor")], "ThisIsACustomFlag\nDefaultValue\n", isMetaProgram: true);
    }

    [Test]
    public void CompileFlagBool()
    {
        TestRunner.TestResult([FullPath("CompileFlagBool/Meta.raptor")], "true\nfalse\ntrue\n", isMetaProgram: true);
    }

    [Test]
    public void CompileFlagI32()
    {
        TestRunner.TestResult([FullPath("CompileFlagI32/Meta.raptor")], "5\n0\n", isMetaProgram: true);
    }

    private static string FullPath(string relativePath)
    {
        return Path.Combine("MetaProgram/Scripts", relativePath);
    }

    private static void TidyUp()
    {
        File.Delete("metaLib.lib");
        File.Delete("metaLib.raptormanifest");
        File.Delete("metaLib.obj");
        File.Delete("metaLib.pdb");
    }
}

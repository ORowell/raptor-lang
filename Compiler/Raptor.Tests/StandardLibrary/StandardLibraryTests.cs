namespace Raptor.Tests.StandardLibrary;

[TestFixture]
public class StandardLibraryTests
{
    [TestCase("LinkedList", "LinkedList tests passed\n")]
    [TestCase("HashSet", "HashSet tests passed\n")]
    [TestCase("HashMap", "HashMap tests passed\n")]
    [TestCase("ToString", "-123 - 4\n0 - 1\n123 - 3\n-12345 - 6\n0 - 1\n12345 - 5\n-1234567890 - 11\n0 - 1\n1234567890 - 10\n-1234567890 - 11\n0 - 1\n1234567890 - 10\n-123.456 - 8\n0 - 1\n123.456 - 7\n-1234.56 - 8\n0 - 1\n1234.56 - 7\nfalse - 5\ntrue - 4\n")]
    [TestCase("ConsoleWrite", "Hello, world\n100%s %d %%\n\n")]
    [TestCase("LoggerDefault", "[DEBUG] debug message\n[INFO] info message\n[WARN] warn message\n[ERROR] error message\n[INFO] no newline, [WARN] same line\n[INFO] 100%s %d %%\n[ERROR] \nno level\nno level, same line\n100%s %d %%\n\n")]
    [TestCase("LoggerCustomHandler", "custom 0 1: first\ncustom 3 0: second\ncustom 2 1: third\ncustom -1 1: fourth\ncustom -1 0: fifth\n5 logs, last level -1\n[INFO] default again\ndefault no level\n")]
    [TestCase("ConsoleCustomHandler", "custom input\n2 writes\n")]
    [TestCase("FileCustomHandler", "read: custom contents\nfiles: 1\nfile exists: 1\ndirectory exists: 0\n8 calls\n")]
    [TestCase("File", "exists before: 0\ncreate: 0\nexists after create: 1\ncreate again fails: 1\nempty read length: 0\nwrite: 0\nappend: 0\nread: Hello, world\noverwrite: 0\nread: new\nfile is not directory: 0\ndir exists: 1\ndir is not file: 0\nmissing dir: 0\nlisted: 1\nlisted dot: 0\nlisted missing dir: 0\ndelete: 0\nexists after delete: 0\ndelete again fails: 1\nread missing: 0\n")]
    public void TestResult(string file, string result)
    {
        TestRunner.TestResult(
            [Path.Combine("StandardLibrary/Scripts", $"{file}.raptor")],
            result,
            includeStandardLibrary: true);
    }
}

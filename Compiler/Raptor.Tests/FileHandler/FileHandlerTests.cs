namespace Raptor.Tests.FileHandler;

[TestFixture]
public class FileHandlerTests
{
    [TestCase("CustomHandler", "create 0\nread: contents of a.txt\nwrite 0\nappend 0\ndelete 0\nfiles: 2 (first.txt)\nfile exists: 1\nmissing file exists: 0\ndirectory exists: 0\nmissing directory exists: 1\n10 calls\n")]
    [TestCase("DefaultCreatePanics", "The program panicked with message: Unimplemented file creation")]
    [TestCase("DefaultReadPanics", "The program panicked with message: Unimplemented file reading")]
    [TestCase("DefaultWritePanics", "The program panicked with message: Unimplemented file writing")]
    [TestCase("DefaultAppendPanics", "The program panicked with message: Unimplemented file appending")]
    [TestCase("DefaultDeletePanics", "The program panicked with message: Unimplemented file deletion")]
    [TestCase("DefaultGetFilesInDirectoryPanics", "The program panicked with message: Unimplemented directory listing")]
    [TestCase("DefaultFileExistsPanics", "The program panicked with message: Unimplemented file existence check")]
    [TestCase("DefaultDirectoryExistsPanics", "The program panicked with message: Unimplemented directory existence check")]
    public void TestResult(string file, string result)
    {
        TestRunner.TestResult([Path.Combine("FileHandler/Scripts", $"{file}.raptor")], result);
    }
}

namespace Raptor.Tests.ProjectCreator;

[TestFixture]
public class ProjectCreatorTests
{
    // TestRunner expects the executable to be called "test"
    private const string ProjectName = "test";

    [SetUp]
    [TearDown]
    public void DeleteProject()
    {
        if (Directory.Exists(ProjectName))
        {
            Directory.Delete(ProjectName, true);
        }
    }

    [Test]
    public void CreatedExeProjectBuildsAndRuns()
    {
        Console.ProjectCreator.Create(["/new", ProjectName, "exe"], new StoreLogger());

        string metaFile = Path.GetFullPath(Path.Combine(ProjectName, "Meta.raptor"));
        Assert.IsTrue(File.Exists(metaFile), "Project creator did not create the meta program.");

        // The test runner treats absolute paths as-is
        TestRunner.TestResult([metaFile], "Hello, world!\n", isMetaProgram: true);
    }
}

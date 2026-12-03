using System.Text.RegularExpressions;
using Microsoft.Extensions.DependencyInjection;
using StudentManagementApp.Controllers;
using StudentManagementApp.Data;
using StudentManagementApp.Models;
using StudentManagementApp.Services;

namespace StudentManagementApp.Tests
{
    // Tasks 4.7 / 4.8 - manual DI vs container, and the one-line repository swap.
    public class CompositionTests
    {
        // A full session: list, add, duplicate add, update, delete, teachers, log, exit.
        private const string Script =
            "1\n1\n3\nKiran Das\n21\nCS104\nkiran@school.edu\n3\nDup\n20\ncs101\nd@x.edu\n4\n2\nRavi Kumar\n23\nCS102\nravi@school.edu\n5\n3\n1\n0\n" +
            "2\n3\nNeha Shah\nneha@school.edu\nLecturer\n1\n0\n3\n0\n";

        // Log times differ between runs; everything else must be byte-for-byte identical.
        private static string Normalise(string output) => Regex.Replace(output, @"\d{2}:\d{2}:\d{2}", "hh:mm:ss");

        private static string RunMain(params string[] args) =>
            Normalise(ConsoleCapture.Run(() => Program.Main(args), Script));

        [Fact]
        public void ContainerResolvedApp_RunsIdenticallyToManualVersion()
        {
            string container = RunMain();
            string manual = RunMain("--manual");

            Assert.Equal(manual, container);
            Assert.Contains("[OK] Student Kiran Das added with Id 4.", container);
            Assert.Contains("Roll number cs101 already exists.", container);
            Assert.Contains("[OK] Student Meena Iyer deleted.", container);
            Assert.Contains("[OK] Teacher Neha Shah added with Id 3.", container);
            Assert.Contains("Goodbye!", container);
        }

        [Fact]
        public void SwappingTheRepository_ChangesNothingElse()
        {
            Assert.Equal(RunMain("--manual"), RunMain("--manual", "--dictionary"));
            Assert.Equal(RunMain(), RunMain("--dictionary"));
        }

        [Fact]
        public void TransactionLog_ShowsEveryMutation_InOrder()
        {
            string output = RunMain();

            int add = output.IndexOf("| 1 | hh:mm:ss | ADD    | Student | 4", StringComparison.Ordinal);
            int update = output.IndexOf("| 2 | hh:mm:ss | UPDATE | Student | 2", StringComparison.Ordinal);
            int delete = output.IndexOf("| 3 | hh:mm:ss | DELETE | Student | 3", StringComparison.Ordinal);
            int teacher = output.IndexOf("| 4 | hh:mm:ss | ADD    | Teacher | 3", StringComparison.Ordinal);

            Assert.True(add > 0 && add < update && update < delete && delete < teacher, output);
        }

        [Fact]
        public void RepoTestFlag_RunsTheThrowawayCheck()
        {
            string output = ConsoleCapture.Run(() => Program.Main(new[] { "--repo-test" }));
            Assert.Contains("Delete   -> True, count 3", output);
        }

        [Fact]
        public void Container_Lifetimes_SingletonStateTransientLogic()
        {
            using ServiceProvider provider = Program.BuildServiceProvider();

            Assert.Same(provider.GetRequiredService<IRepository<Student>>(), provider.GetRequiredService<IRepository<Student>>());
            Assert.Same(provider.GetRequiredService<ITransactionLog>(), provider.GetRequiredService<ITransactionLog>());
            Assert.NotSame(provider.GetRequiredService<IStudentService>(), provider.GetRequiredService<IStudentService>());
            Assert.NotSame(provider.GetRequiredService<StudentController>(), provider.GetRequiredService<StudentController>());
            Assert.IsType<InMemoryRepository<Teacher>>(provider.GetRequiredService<IRepository<Teacher>>());
        }

        [Fact]
        public void Container_SharesOneStoreAcrossServiceInstances()
        {
            using ServiceProvider provider = Program.BuildServiceProvider();

            provider.GetRequiredService<IStudentService>().AddStudent(new StudentRequest("Kiran", 21, "CS104", "k@x.edu"));

            Assert.Equal(4, provider.GetRequiredService<IStudentService>().GetAll().Count);   // a NEW service instance sees it
            Assert.Single(provider.GetRequiredService<ITransactionLog>().Entries);
        }

        [Fact]
        public void Container_DictionaryFlag_UsesTheOtherRepository_AndSeeds()
        {
            using ServiceProvider provider = Program.BuildServiceProvider(useDictionary: true);

            var repo = provider.GetRequiredService<IRepository<Student>>();
            Assert.IsType<DictionaryRepository<Student>>(repo);
            Assert.Equal(3, repo.GetAll().Count());
            Assert.NotNull(provider.GetRequiredService<AppController>());
        }

        [Fact]
        public void ManualComposition_StartsWithSeededDataAndEmptyLog()
        {
            string output = Normalise(ConsoleCapture.Run(() => Program.BuildManually().Run(), "1\n1\n0\n3\n0\n"));

            Assert.Contains("3 student(s).", output);
            Assert.Contains("Transaction log is empty.", output);
        }
    }
}

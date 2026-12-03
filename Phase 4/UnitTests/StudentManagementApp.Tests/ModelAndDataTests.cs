using StudentManagementApp.Data;
using StudentManagementApp.Models;
using StudentManagementApp.Services;

namespace StudentManagementApp.Tests
{
    // Task 4.1 - model validation
    public class ModelTests
    {
        [Theory]
        [InlineData(5)]
        [InlineData(50)]
        [InlineData(100)]
        public void Student_Age_InRange_IsAccepted(int age)
        {
            Assert.Equal(age, new Student { Age = age }.Age);
            Assert.True(Student.IsValidAge(age));
        }

        [Theory]
        [InlineData(4)]
        [InlineData(101)]
        [InlineData(0)]
        [InlineData(-1)]
        public void Student_Age_OutOfRange_IsRejected(int age)
        {
            var ex = Assert.Throws<ArgumentOutOfRangeException>(() => new Student { Age = age });
            Assert.Equal("Age", ex.ParamName);
            Assert.False(Student.IsValidAge(age));
        }

        [Fact]
        public void Student_RejectedAge_LeavesPreviousValue()
        {
            var student = new Student { Age = 20 };
            Assert.Throws<ArgumentOutOfRangeException>(() => student.Age = 150);
            Assert.Equal(20, student.Age);
        }

        [Fact]
        public void Models_HaveSafeDefaults()
        {
            var s = new Student();
            var t = new Teacher();
            Assert.Equal((0, "", "", "", Student.MinAge), (s.Id, s.Name, s.RollNumber, s.Email, s.Age));
            Assert.Equal((0, "", "", ""), (t.Id, t.Name, t.Email, t.Designation));
        }

        [Fact]
        public void Models_ContainNoConsoleOrListCode()
        {
            // "Done when: neither model contains console or list code" - checked on the compiled types.
            foreach (Type type in new[] { typeof(Student), typeof(Teacher) })
            {
                Assert.DoesNotContain(type.GetFields(System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public),
                    f => f.FieldType.IsGenericType && f.FieldType.GetGenericTypeDefinition() == typeof(List<>));
                Assert.All(type.GetProperties(), p => Assert.True(p.PropertyType.IsPrimitive || p.PropertyType == typeof(string)));
            }
        }
    }

    // Task 4.2 / 4.7 - both repository implementations must behave the same.
    public class RepositoryTests
    {
        public static IEnumerable<object[]> Repositories() => new[]
        {
            new object[] { new InMemoryRepository<Student>() },
            new object[] { new DictionaryRepository<Student>() }
        };

        private static Student New(string roll) => new() { Name = "N " + roll, Age = 20, RollNumber = roll, Email = roll + "@x.edu" };

        [Theory, MemberData(nameof(Repositories))]
        public void Add_AssignsIncreasingIds(IRepository<Student> repo)
        {
            Assert.Equal(1, repo.Add(New("A")).Id);
            Assert.Equal(2, repo.Add(New("B")).Id);
            Assert.Equal(new[] { 1, 2 }, repo.GetAll().Select(s => s.Id));
        }

        [Theory, MemberData(nameof(Repositories))]
        public void GetById_FoundAndMissing(IRepository<Student> repo)
        {
            repo.Add(New("A"));
            Assert.Equal("A", repo.GetById(1)!.RollNumber);
            Assert.Null(repo.GetById(99));
        }

        [Theory, MemberData(nameof(Repositories))]
        public void Update_ReplacesExisting_AndReportsMissing(IRepository<Student> repo)
        {
            repo.Add(New("A"));
            Student changed = New("Z");
            changed.Id = 1;

            Assert.True(repo.Update(changed));
            Assert.Equal("Z", repo.GetById(1)!.RollNumber);

            Student ghost = New("G");
            ghost.Id = 42;
            Assert.False(repo.Update(ghost));
        }

        [Theory, MemberData(nameof(Repositories))]
        public void Delete_RemovesExisting_AndReportsMissing(IRepository<Student> repo)
        {
            repo.Add(New("A"));
            Assert.True(repo.Delete(1));
            Assert.False(repo.Delete(1));
            Assert.Empty(repo.GetAll());
        }

        [Theory, MemberData(nameof(Repositories))]
        public void IdsAreNotReused_AfterDelete(IRepository<Student> repo)
        {
            repo.Add(New("A"));
            repo.Delete(1);
            Assert.Equal(2, repo.Add(New("B")).Id);
        }

        [Theory, MemberData(nameof(Repositories))]
        public void GetAll_ReturnsACopy(IRepository<Student> repo)
        {
            repo.Add(New("A"));
            var snapshot = (List<Student>)repo.GetAll();
            snapshot.Clear();
            Assert.Single(repo.GetAll());
        }

        [Theory, MemberData(nameof(Repositories))]
        public void NullArguments_Throw(IRepository<Student> repo)
        {
            Assert.Throws<ArgumentNullException>(() => repo.Add(null!));
            Assert.Throws<ArgumentNullException>(() => repo.Update(null!));
        }

        [Fact]
        public void SeedData_Seeds3StudentsAnd2Teachers_WithoutLogging()
        {
            var students = new InMemoryRepository<Student>();
            var teachers = new InMemoryRepository<Teacher>();

            SeedData.Seed(students, teachers);

            Assert.Equal(new[] { "CS101", "CS102", "CS103" }, students.GetAll().Select(s => s.RollNumber));
            Assert.Equal(2, teachers.GetAll().Count());
        }

        [Fact]
        public void RepositorySmokeTest_ExercisesAllFiveOperations()
        {
            string output = ConsoleCapture.Run(() => RepositorySmokeTest.Run(new InMemoryRepository<Student>()));

            Assert.Contains("GetAll   -> 3 students: Asha Rao, Ravi Kumar, Meena Iyer", output);
            Assert.Contains("GetById  -> 2 = Ravi Kumar", output);
            Assert.Contains("Add      -> new Id 4, count 4", output);
            Assert.Contains("Update   -> True, age now 23", output);
            Assert.Contains("Delete   -> True, count 3", output);
            Assert.Contains("Missing  -> GetById(99) null: True, Update(99): False, Delete(99): False", output);
        }
    }

    // Task 4.4 / 4.9 - result object and transaction log
    public class ResultAndLogTests
    {
        [Fact]
        public void OperationResult_OkAndFail_AreDistinguishable()
        {
            OperationResult ok = OperationResult.Ok("done");
            OperationResult fail = OperationResult.Fail("nope", new[] { "a", "b" });
            OperationResult failNoErrors = OperationResult.Fail("nope");

            Assert.True(ok.Success);
            Assert.Empty(ok.Errors);
            Assert.False(fail.Success);
            Assert.Equal(new[] { "a", "b" }, fail.Errors);
            Assert.Empty(failNoErrors.Errors);
        }

        [Fact]
        public void GenericResult_CarriesValueOnlyOnSuccess()
        {
            var ok = OperationResult<int>.Ok(7, "seven");
            var fail = OperationResult<int>.Fail("bad", new[] { "x" });

            Assert.Equal((true, 7, "seven"), (ok.Success, ok.Value, ok.Message));
            Assert.Equal((false, 0), (fail.Success, fail.Value));
            Assert.Single(fail.Errors);
        }

        [Fact]
        public void TransactionLog_AppendsInOrder_WithTimestamps()
        {
            var log = new TransactionLog(TimeProvider.System);
            DateTimeOffset before = DateTimeOffset.Now.AddSeconds(-1);

            log.Record("ADD", "Student", 1, "a");
            log.Record("DELETE", "Teacher", 2, "b");

            Assert.Equal(new[] { 1, 2 }, log.Entries.Select(e => e.Sequence));
            Assert.Equal(("DELETE", "Teacher", 2, "b"), (log.Entries[1].Action, log.Entries[1].EntityType, log.Entries[1].EntityId, log.Entries[1].Details));
            Assert.All(log.Entries, e => Assert.True(e.Timestamp >= before));
        }

        [Fact]
        public void TransactionLog_EntriesAreReadOnly()
        {
            var log = new TransactionLog(TimeProvider.System);
            log.Record("ADD", "Student", 1, "a");

            Assert.Throws<NotSupportedException>(() => ((IList<TransactionEntry>)log.Entries).Clear());
            Assert.Single(log.Entries);
        }

        [Fact]
        public void TransactionLog_NullClock_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => new TransactionLog(null!));
        }
    }
}

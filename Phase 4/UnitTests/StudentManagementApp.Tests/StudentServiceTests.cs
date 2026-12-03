using StudentManagementApp.Data;
using StudentManagementApp.Models;
using StudentManagementApp.Services;

namespace StudentManagementApp.Tests
{
    // Tasks 4.3 / 4.4 / 4.9 - the service is the primary tested unit; the repository is mocked with Moq.
    public class StudentServiceTests
    {
        private readonly Mock<IRepository<Student>> _repo = new();
        private readonly Mock<ITransactionLog> _log = new();
        private readonly List<Student> _existing = new()
        {
            new Student { Id = 1, Name = "Asha Rao", Age = 20, RollNumber = "CS101", Email = "asha@school.edu" },
            new Student { Id = 2, Name = "Ravi Kumar", Age = 22, RollNumber = "CS102", Email = "ravi@school.edu" }
        };

        public StudentServiceTests()
        {
            _repo.Setup(r => r.GetAll()).Returns(() => _existing);
            _repo.Setup(r => r.GetById(It.IsAny<int>())).Returns((int id) => _existing.FirstOrDefault(s => s.Id == id));
            _repo.Setup(r => r.Add(It.IsAny<Student>())).Returns((Student s) => { s.Id = 3; return s; });
            _repo.Setup(r => r.Update(It.IsAny<Student>())).Returns(true);
            _repo.Setup(r => r.Delete(It.IsAny<int>())).Returns(true);
        }

        private StudentService Service => new(_repo.Object, _log.Object);

        private static StudentRequest Valid(string roll = "CS200") => new("Kiran Das", 21, roll, "kiran@school.edu");

        // ---------- Add ----------
        [Fact]
        public void AddStudent_Valid_SucceedsAndSavesThroughRepository()
        {
            OperationResult<Student> result = Service.AddStudent(new StudentRequest("  Kiran Das ", 21, " cs200 ", " kiran@school.edu "));

            Assert.True(result.Success);
            Assert.Empty(result.Errors);
            Assert.Equal(3, result.Value!.Id);
            Assert.Equal("Student Kiran Das added with Id 3.", result.Message);
            _repo.Verify(r => r.Add(It.Is<Student>(s =>
                s.Name == "Kiran Das" && s.Age == 21 && s.RollNumber == "CS200" && s.Email == "kiran@school.edu")), Times.Once);
        }

        [Theory]
        [InlineData("CS101")]
        [InlineData("cs101")]
        [InlineData(" CS101 ")]
        public void AddStudent_DuplicateRollNumber_IsRejected(string roll)
        {
            OperationResult<Student> result = Service.AddStudent(Valid(roll));

            Assert.False(result.Success);
            Assert.Null(result.Value);
            Assert.Contains("Roll number CS101 already exists.", result.Errors, StringComparer.OrdinalIgnoreCase);
            _repo.Verify(r => r.Add(It.IsAny<Student>()), Times.Never);
        }

        [Theory]
        [InlineData(4)]
        [InlineData(101)]
        [InlineData(0)]
        [InlineData(-5)]
        [InlineData(null)]
        public void AddStudent_InvalidAge_IsRejected(int? age)
        {
            OperationResult<Student> result = Service.AddStudent(Valid() with { Age = age });

            Assert.False(result.Success);
            Assert.Equal("Age must be a whole number between 5 and 100.", Assert.Single(result.Errors));
            _repo.Verify(r => r.Add(It.IsAny<Student>()), Times.Never);
        }

        [Theory]
        [InlineData(5)]
        [InlineData(100)]
        public void AddStudent_BoundaryAges_AreAccepted(int age)
        {
            Assert.True(Service.AddStudent(Valid() with { Age = age }).Success);
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("   ")]
        public void AddStudent_EmptyName_IsRejected(string? name)
        {
            OperationResult<Student> result = Service.AddStudent(Valid() with { Name = name });

            Assert.False(result.Success);
            Assert.Equal("Name is required.", Assert.Single(result.Errors));
            _repo.Verify(r => r.Add(It.IsAny<Student>()), Times.Never);
        }

        [Theory]
        [InlineData(null)]
        [InlineData(" ")]
        public void AddStudent_MissingRollNumber_IsRejected(string? roll)
        {
            Assert.Equal("Roll number is required.", Assert.Single(Service.AddStudent(Valid() with { RollNumber = roll }).Errors));
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("no-at-sign")]
        public void AddStudent_InvalidEmail_IsRejected(string? email)
        {
            Assert.Equal("A valid email address is required.", Assert.Single(Service.AddStudent(Valid() with { Email = email }).Errors));
        }

        [Fact]
        public void AddStudent_ReportsEveryBrokenRuleAtOnce()
        {
            OperationResult<Student> result = Service.AddStudent(new StudentRequest("", 200, "CS101", "x"));

            Assert.Equal(4, result.Errors.Count);
            Assert.Equal("Student was not added.", result.Message);
        }

        [Fact]
        public void AddStudent_NullRequest_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => Service.AddStudent(null!));
        }

        // ---------- Get ----------
        [Fact]
        public void GetAll_ReturnsRepositoryData()
        {
            Assert.Equal(new[] { 1, 2 }, Service.GetAll().Select(s => s.Id));
        }

        [Fact]
        public void GetById_Found_And_Missing()
        {
            Assert.Equal("Asha Rao", Service.GetById(1).Value!.Name);

            OperationResult<Student> missing = Service.GetById(42);
            Assert.False(missing.Success);
            Assert.Equal("Student with Id 42 was not found.", missing.Message);
        }

        // ---------- Update ----------
        [Fact]
        public void UpdateStudent_Valid_SucceedsKeepingTheId()
        {
            OperationResult<Student> result = Service.UpdateStudent(2, new StudentRequest("Ravi K", 23, "CS102", "ravi.k@school.edu"));

            Assert.True(result.Success);
            Assert.Equal(2, result.Value!.Id);
            _repo.Verify(r => r.Update(It.Is<Student>(s => s.Id == 2 && s.Age == 23 && s.Name == "Ravi K")), Times.Once);
        }

        [Fact]
        public void UpdateStudent_KeepingItsOwnRollNumber_IsNotADuplicate()
        {
            Assert.True(Service.UpdateStudent(1, Valid("CS101")).Success);
        }

        [Fact]
        public void UpdateStudent_TakingAnotherStudentsRollNumber_IsRejected()
        {
            OperationResult<Student> result = Service.UpdateStudent(1, Valid("CS102"));

            Assert.False(result.Success);
            Assert.Equal("Student was not updated.", result.Message);
            _repo.Verify(r => r.Update(It.IsAny<Student>()), Times.Never);
        }

        [Fact]
        public void UpdateStudent_MissingId_FailsCleanly()
        {
            OperationResult<Student> result = Service.UpdateStudent(99, Valid());

            Assert.False(result.Success);
            Assert.Equal("Student with Id 99 was not found.", result.Message);
            _repo.Verify(r => r.Update(It.IsAny<Student>()), Times.Never);
            _log.Verify(l => l.Record(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<int>(), It.IsAny<string>()), Times.Never);
        }

        [Fact]
        public void UpdateStudent_RepositoryReportsMissing_FailsCleanly()
        {
            _repo.Setup(r => r.Update(It.IsAny<Student>())).Returns(false);

            OperationResult<Student> result = Service.UpdateStudent(1, Valid());

            Assert.False(result.Success);
            _log.Verify(l => l.Record(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<int>(), It.IsAny<string>()), Times.Never);
        }

        // ---------- Delete ----------
        [Fact]
        public void DeleteStudent_Existing_Succeeds()
        {
            OperationResult result = Service.DeleteStudent(1);

            Assert.True(result.Success);
            Assert.Equal("Student Asha Rao deleted.", result.Message);
            _repo.Verify(r => r.Delete(1), Times.Once);
        }

        [Fact]
        public void DeleteStudent_MissingId_FailsCleanly()
        {
            OperationResult result = Service.DeleteStudent(99);

            Assert.False(result.Success);
            Assert.Equal("Student with Id 99 was not found.", result.Message);
            _repo.Verify(r => r.Delete(It.IsAny<int>()), Times.Never);
        }

        [Fact]
        public void DeleteStudent_RepositoryReportsMissing_FailsCleanly()
        {
            _repo.Setup(r => r.Delete(1)).Returns(false);
            Assert.False(Service.DeleteStudent(1).Success);
            _log.Verify(l => l.Record(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<int>(), It.IsAny<string>()), Times.Never);
        }

        // ---------- Transaction log ----------
        [Fact]
        public void EveryMutation_IsRecordedInTheLog_InOrder()
        {
            var log = new TransactionLog(TimeProvider.System);
            var service = new StudentService(_repo.Object, log);

            service.AddStudent(Valid());
            service.UpdateStudent(2, new StudentRequest("Ravi K", 23, "CS102", "ravi@school.edu"));
            service.DeleteStudent(1);

            Assert.Equal(new[] { "ADD", "UPDATE", "DELETE" }, log.Entries.Select(e => e.Action));
            Assert.Equal(new[] { 1, 2, 3 }, log.Entries.Select(e => e.Sequence));
            Assert.Equal(new[] { 3, 2, 1 }, log.Entries.Select(e => e.EntityId));
            Assert.All(log.Entries, e => Assert.Equal("Student", e.EntityType));
            Assert.Equal("Kiran Das, 21, CS200, kiran@school.edu", log.Entries[0].Details);
            Assert.Equal("Ravi Kumar, 22, CS102, ravi@school.edu -> Ravi K, 23, CS102, ravi@school.edu", log.Entries[1].Details);
        }

        [Fact]
        public void FailedOperations_AndReads_AreNotLogged()
        {
            Service.AddStudent(Valid("CS101"));
            Service.UpdateStudent(99, Valid());
            Service.DeleteStudent(99);
            Service.GetAll();
            Service.GetById(1);

            _log.Verify(l => l.Record(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<int>(), It.IsAny<string>()), Times.Never);
        }

        [Fact]
        public void SuccessfulAdd_RecordsExactlyOneEntry()
        {
            Service.AddStudent(Valid());
            _log.Verify(l => l.Record("ADD", "Student", 3, It.IsAny<string>()), Times.Once);
        }

        [Fact]
        public void Constructor_NullDependencies_Throw()
        {
            Assert.Throws<ArgumentNullException>(() => new StudentService(null!, _log.Object));
            Assert.Throws<ArgumentNullException>(() => new StudentService(_repo.Object, null!));
        }
    }
}

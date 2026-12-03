using StudentManagementApp.Data;
using StudentManagementApp.Models;
using StudentManagementApp.Services;

namespace StudentManagementApp.Tests
{
    // Task 4.10 - teacher slice service, repository mocked with Moq.
    public class TeacherServiceTests
    {
        private readonly Mock<IRepository<Teacher>> _repo = new();
        private readonly TransactionLog _log = new(TimeProvider.System);
        private readonly List<Teacher> _existing = new()
        {
            new Teacher { Id = 1, Name = "Dr. Kavitha Nair", Email = "kavitha@school.edu", Designation = "Professor" },
            new Teacher { Id = 2, Name = "Arjun Menon", Email = "arjun@school.edu", Designation = "Lecturer" }
        };

        public TeacherServiceTests()
        {
            _repo.Setup(r => r.GetAll()).Returns(() => _existing);
            _repo.Setup(r => r.GetById(It.IsAny<int>())).Returns((int id) => _existing.FirstOrDefault(t => t.Id == id));
            _repo.Setup(r => r.Add(It.IsAny<Teacher>())).Returns((Teacher t) => { t.Id = 3; return t; });
            _repo.Setup(r => r.Update(It.IsAny<Teacher>())).Returns(true);
            _repo.Setup(r => r.Delete(It.IsAny<int>())).Returns(true);
        }

        private TeacherService Service => new(_repo.Object, _log);
        private static TeacherRequest Valid(string email = "neha@school.edu") => new("Neha Shah", email, "Lecturer");

        [Fact]
        public void AddTeacher_Valid_Succeeds_AndIsLogged()
        {
            OperationResult<Teacher> result = Service.AddTeacher(new TeacherRequest(" Neha Shah ", " neha@school.edu ", " Lecturer "));

            Assert.True(result.Success);
            Assert.Equal(3, result.Value!.Id);
            Assert.Equal("Neha Shah", result.Value.Name);
            TransactionEntry entry = Assert.Single(_log.Entries);
            Assert.Equal(("ADD", "Teacher", 3), (entry.Action, entry.EntityType, entry.EntityId));
        }

        [Fact]
        public void AddTeacher_InvalidInput_ReportsEveryError()
        {
            OperationResult<Teacher> result = Service.AddTeacher(new TeacherRequest(" ", "bad", null));

            Assert.False(result.Success);
            Assert.Equal(new[] { "Name is required.", "A valid email address is required.", "Designation is required." }, result.Errors);
            _repo.Verify(r => r.Add(It.IsAny<Teacher>()), Times.Never);
        }

        [Fact]
        public void AddTeacher_DuplicateEmail_IsRejected()
        {
            OperationResult<Teacher> result = Service.AddTeacher(Valid("ARJUN@school.edu"));
            Assert.Contains("already used", Assert.Single(result.Errors));
        }

        [Fact]
        public void AddTeacher_NullRequest_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => Service.AddTeacher(null!));
        }

        [Fact]
        public void GetAll_And_GetById()
        {
            Assert.Equal(2, Service.GetAll().Count);
            Assert.True(Service.GetById(1).Success);
            Assert.Equal("Teacher with Id 9 was not found.", Service.GetById(9).Message);
        }

        [Fact]
        public void UpdateTeacher_Valid_KeepsOwnEmail_AndIsLogged()
        {
            OperationResult<Teacher> result = Service.UpdateTeacher(2, new TeacherRequest("Arjun Menon", "arjun@school.edu", "Senior Lecturer"));

            Assert.True(result.Success);
            Assert.Equal("Senior Lecturer", result.Value!.Designation);
            Assert.Equal("UPDATE", Assert.Single(_log.Entries).Action);
        }

        [Fact]
        public void UpdateTeacher_Failures_AreClean()
        {
            Assert.Equal("Teacher with Id 9 was not found.", Service.UpdateTeacher(9, Valid()).Message);
            Assert.Equal("Teacher was not updated.", Service.UpdateTeacher(1, Valid("arjun@school.edu")).Message);

            _repo.Setup(r => r.Update(It.IsAny<Teacher>())).Returns(false);
            Assert.False(Service.UpdateTeacher(1, Valid()).Success);
            Assert.Empty(_log.Entries);
        }

        [Fact]
        public void DeleteTeacher_Existing_And_Missing()
        {
            Assert.Equal("Teacher Arjun Menon deleted.", Service.DeleteTeacher(2).Message);
            Assert.False(Service.DeleteTeacher(9).Success);
            Assert.Equal("DELETE", Assert.Single(_log.Entries).Action);
        }

        [Fact]
        public void Constructor_NullDependencies_Throw()
        {
            Assert.Throws<ArgumentNullException>(() => new TeacherService(null!, _log));
            Assert.Throws<ArgumentNullException>(() => new TeacherService(_repo.Object, null!));
        }
    }
}

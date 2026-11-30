using StrategyRepositoryAdapter.Repository;

namespace StrategyRepositoryAdapter.Tests
{
    // Task 3.8 - Repository + Unit of Work
    public class RepositoryTests
    {
        private static UnitOfWork Seeded()
        {
            var uow = new UnitOfWork();
            uow.Students.Add(new Student(1, "Asha", "asha@uni.edu"));
            uow.Students.Add(new Student(2, "Ravi", "ravi@uni.edu"));
            uow.Courses.Add(new Course(101, "C#", 4));
            uow.Courses.Add(new Course(102, "Patterns", 3));
            uow.Save();
            return uow;
        }

        [Fact]
        public void BothRepositories_ImplementTheSharedGenericInterface()
        {
            using var uow = new UnitOfWork();
            Assert.IsAssignableFrom<IRepository<Student>>(uow.Students);
            Assert.IsAssignableFrom<IRepository<Course>>(uow.Courses);
            Assert.IsType<StudentRepository>(uow.Students);
            Assert.IsType<CourseRepository>(uow.Courses);
        }

        [Fact]
        public void Add_IsOnlyVisibleAfterSave()
        {
            using var uow = new UnitOfWork();
            uow.Students.Add(new Student(1, "Asha", "asha@uni.edu"));

            Assert.True(uow.HasPendingChanges);
            Assert.Null(uow.Students.GetById(1));
            Assert.Equal(1, uow.Save());
            Assert.False(uow.HasPendingChanges);
            Assert.Equal("Asha", uow.Students.GetById(1)!.Name);
        }

        [Fact]
        public void Save_CommitsChangesAcrossBothRepositories()
        {
            using UnitOfWork uow = Seeded();

            Assert.Equal(new[] { 1, 2 }, uow.Students.GetAll().Select(s => s.Id));
            Assert.Equal(new[] { 101, 102 }, uow.Courses.GetAll().Select(c => c.Id));
        }

        [Fact]
        public void Update_ReplacesEntity()
        {
            using UnitOfWork uow = Seeded();
            uow.Courses.Update(new Course(101, "Advanced C#", 5));

            Assert.Equal(1, uow.Save());
            Assert.Equal(new Course(101, "Advanced C#", 5), uow.Courses.GetById(101));
        }

        [Fact]
        public void Delete_RemovesEntity()
        {
            using UnitOfWork uow = Seeded();
            uow.Students.Delete(1);
            uow.Save();

            Assert.Null(uow.Students.GetById(1));
            Assert.Single(uow.Students.GetAll());
        }

        [Fact]
        public void GetById_Missing_ReturnsNull()
        {
            using var uow = new UnitOfWork();
            Assert.Null(uow.Courses.GetById(999));
            Assert.Empty(uow.Courses.GetAll());
        }

        [Fact]
        public void Save_WithNoChanges_ReturnsZero()
        {
            using var uow = new UnitOfWork();
            Assert.Equal(0, uow.Save());
        }

        [Fact]
        public void Save_DuplicateAdd_ThrowsAndWritesNothing()
        {
            using UnitOfWork uow = Seeded();
            uow.Courses.Add(new Course(103, "New", 2));         // valid
            uow.Students.Add(new Student(1, "Dup", "d@uni.edu")); // invalid

            Assert.Throws<InvalidOperationException>(() => uow.Save());
            Assert.Null(uow.Courses.GetById(103));               // all-or-nothing
            Assert.True(uow.HasPendingChanges);
        }

        [Fact]
        public void Save_DuplicateAddWithinSameBatch_Throws()
        {
            using var uow = new UnitOfWork();
            uow.Students.Add(new Student(5, "A", "a@x"));
            uow.Students.Add(new Student(5, "B", "b@x"));
            Assert.Throws<InvalidOperationException>(() => uow.Save());
        }

        [Fact]
        public void Save_UpdateOrDeleteMissing_ThrowsKeyNotFound()
        {
            using var uow = new UnitOfWork();
            uow.Students.Update(new Student(9, "Ghost", "g@x"));
            Assert.Throws<KeyNotFoundException>(() => uow.Save());

            uow.DiscardChanges();
            uow.Courses.Delete(9);
            Assert.Throws<KeyNotFoundException>(() => uow.Save());
        }

        [Fact]
        public void AddThenDelete_InSameBatch_IsValid()
        {
            using var uow = new UnitOfWork();
            uow.Students.Add(new Student(7, "Temp", "t@x"));
            uow.Students.Delete(7);

            Assert.Equal(2, uow.Save());
            Assert.Null(uow.Students.GetById(7));
        }

        [Fact]
        public void DiscardChanges_DropsPendingWork()
        {
            using var uow = new UnitOfWork();
            uow.Students.Add(new Student(1, "Asha", "a@x"));
            uow.DiscardChanges();

            Assert.False(uow.HasPendingChanges);
            Assert.Equal(0, uow.Save());
        }

        [Fact]
        public void Dispose_DropsUnsavedChanges_AndBlocksSave()
        {
            var db = new InMemoryDatabase();
            var uow = new UnitOfWork(db);
            uow.Students.Add(new Student(1, "Asha", "a@x"));
            uow.Dispose();

            Assert.False(uow.HasPendingChanges);
            Assert.Throws<ObjectDisposedException>(() => uow.Save());
            Assert.Empty(new UnitOfWork(db).Students.GetAll());
        }

        [Fact]
        public void SharedDatabase_IsVisibleToANewUnitOfWork()
        {
            var db = new InMemoryDatabase();
            using (var first = new UnitOfWork(db))
            {
                first.Courses.Add(new Course(1, "C#", 3));
                first.Save();
            }
            using var second = new UnitOfWork(db);
            Assert.Equal("C#", second.Courses.GetById(1)!.Title);
        }

        [Fact]
        public void Add_Update_Null_Throw()
        {
            using var uow = new UnitOfWork();
            Assert.Throws<ArgumentNullException>(() => uow.Students.Add(null!));
            Assert.Throws<ArgumentNullException>(() => uow.Students.Update(null!));
        }

        [Fact]
        public void Repository_NullDependencies_Throw()
        {
            Assert.Throws<ArgumentNullException>(() => new StudentRepository(null!, new ChangeTracker()));
            Assert.Throws<ArgumentNullException>(() => new CourseRepository(new InMemoryDatabase(), null!));
        }

        [Fact]
        public void StudentRepository_GetByEmail_IsCaseInsensitive()
        {
            using UnitOfWork uow = Seeded();
            Assert.Equal(2, uow.Students.GetByEmail("RAVI@uni.edu")!.Id);
            Assert.Null(uow.Students.GetByEmail("nobody@uni.edu"));
        }

        [Fact]
        public void CourseRepository_GetWithMinimumCredits_Filters()
        {
            using UnitOfWork uow = Seeded();
            Assert.Equal(new[] { 101 }, uow.Courses.GetWithMinimumCredits(4).Select(c => c.Id));
            Assert.Equal(2, uow.Courses.GetWithMinimumCredits(0).Count());
        }

        [Fact]
        public void ChangeTracker_TracksAndClears()
        {
            var tracker = new ChangeTracker();
            tracker.Track(new PendingChange(typeof(Student), ChangeKind.Deleted, 1, null));
            Assert.Single(tracker.Changes);
            tracker.Clear();
            Assert.Empty(tracker.Changes);
        }

        [Fact]
        public void RepositoryDemo_Run_ShowsStagingSaveAndRejection()
        {
            string output = ConsoleCapture.Run(RepositoryDemo.Run);

            Assert.Contains("Before Save: 0 students", output);
            Assert.Contains("Save() wrote 4 changes", output);
            Assert.Contains("Save() wrote 2 changes", output);
            Assert.Contains("Student 2: Ravi Kumar", output);
            Assert.DoesNotContain("Course  102", output);
            Assert.Contains("Save rejected, nothing written", output);
        }
    }
}

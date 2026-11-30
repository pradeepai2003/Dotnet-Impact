// Task 3.8 - Repository + Unit of Work. The seam every Phase-7 data approach plugs into.
namespace StrategyRepositoryAdapter.Repository
{
    /*
     * IRepository<T> hides HOW data is stored (in-memory today; ADO.NET / Dapper / EF Core later).
     * Callers depend only on this interface, so swapping the storage needs no caller changes.
     *
     * Write methods only STAGE changes; nothing is persisted until IUnitOfWork.Save().
     * That mirrors EF Core's DbSet + SaveChanges(): reads return committed data.
     */
    public interface IRepository<T> where T : class, IEntity
    {
        IEnumerable<T> GetAll();
        T? GetById(int id);
        void Add(T entity);
        void Update(T entity);
        void Delete(int id);
    }

    // Specific repositories can add queries that only make sense for their entity.
    public interface IStudentRepository : IRepository<Student>
    {
        Student? GetByEmail(string email);
    }

    public interface ICourseRepository : IRepository<Course>
    {
        IEnumerable<Course> GetWithMinimumCredits(int credits);
    }

    /*
     * Unit of Work: one object that exposes every repository and commits all of their
     * staged changes together. Either every change is applied, or (on a validation error)
     * none are.
     */
    public interface IUnitOfWork : IDisposable
    {
        IStudentRepository Students { get; }
        ICourseRepository Courses { get; }
        bool HasPendingChanges { get; }
        int Save();               // returns the number of changes written
        void DiscardChanges();
    }

    // ----- In-memory "database" shared by a unit of work -----
    public class InMemoryDatabase
    {
        private readonly Dictionary<Type, Dictionary<int, IEntity>> _tables = new();

        public Dictionary<int, IEntity> Table<T>() where T : IEntity
        {
            if (!_tables.TryGetValue(typeof(T), out var table))
            {
                table = new Dictionary<int, IEntity>();
                _tables[typeof(T)] = table;
            }
            return table;
        }
    }

    public enum ChangeKind { Added, Modified, Deleted }

    public record PendingChange(Type EntityType, ChangeKind Kind, int Id, IEntity? Entity);

    // Collects staged changes from all repositories so Save() can apply them atomically.
    public class ChangeTracker
    {
        private readonly List<PendingChange> _changes = new();

        public IReadOnlyList<PendingChange> Changes => _changes.AsReadOnly();

        public void Track(PendingChange change) => _changes.Add(change);

        public void Clear() => _changes.Clear();
    }

    public class Repository<T> : IRepository<T> where T : class, IEntity
    {
        protected readonly InMemoryDatabase Database;
        private readonly ChangeTracker _tracker;

        public Repository(InMemoryDatabase database, ChangeTracker tracker)
        {
            Database = database ?? throw new ArgumentNullException(nameof(database));
            _tracker = tracker ?? throw new ArgumentNullException(nameof(tracker));
        }

        protected IEnumerable<T> Committed => Database.Table<T>().Values.Cast<T>();

        public IEnumerable<T> GetAll() => Committed.OrderBy(e => e.Id).ToList();

        public T? GetById(int id) => Database.Table<T>().TryGetValue(id, out var e) ? (T)e : null;

        public void Add(T entity)
        {
            ArgumentNullException.ThrowIfNull(entity);
            _tracker.Track(new PendingChange(typeof(T), ChangeKind.Added, entity.Id, entity));
        }

        public void Update(T entity)
        {
            ArgumentNullException.ThrowIfNull(entity);
            _tracker.Track(new PendingChange(typeof(T), ChangeKind.Modified, entity.Id, entity));
        }

        public void Delete(int id) =>
            _tracker.Track(new PendingChange(typeof(T), ChangeKind.Deleted, id, null));
    }

    public class StudentRepository : Repository<Student>, IStudentRepository
    {
        public StudentRepository(InMemoryDatabase database, ChangeTracker tracker) : base(database, tracker) { }

        public Student? GetByEmail(string email) =>
            Committed.FirstOrDefault(s => string.Equals(s.Email, email, StringComparison.OrdinalIgnoreCase));
    }

    public class CourseRepository : Repository<Course>, ICourseRepository
    {
        public CourseRepository(InMemoryDatabase database, ChangeTracker tracker) : base(database, tracker) { }

        public IEnumerable<Course> GetWithMinimumCredits(int credits) =>
            Committed.Where(c => c.Credits >= credits).OrderBy(c => c.Id).ToList();
    }

    public class UnitOfWork : IUnitOfWork
    {
        private readonly InMemoryDatabase _database;
        private readonly ChangeTracker _tracker = new();
        private bool _disposed;

        public IStudentRepository Students { get; }
        public ICourseRepository Courses { get; }
        public bool HasPendingChanges => _tracker.Changes.Count > 0;

        public UnitOfWork(InMemoryDatabase? database = null)
        {
            _database = database ?? new InMemoryDatabase();
            Students = new StudentRepository(_database, _tracker);
            Courses = new CourseRepository(_database, _tracker);
        }

        public int Save()
        {
            ObjectDisposedException.ThrowIf(_disposed, this);

            // 1) Validate every change against a simulated copy first - all or nothing.
            var simulated = new Dictionary<Type, HashSet<int>>();
            HashSet<int> Ids(Type t) => simulated.TryGetValue(t, out var ids)
                ? ids
                : simulated[t] = TableFor(t).Keys.ToHashSet();

            foreach (PendingChange change in _tracker.Changes)
            {
                HashSet<int> ids = Ids(change.EntityType);
                string name = change.EntityType.Name;
                switch (change.Kind)
                {
                    case ChangeKind.Added when !ids.Add(change.Id):
                        throw new InvalidOperationException($"{name} with Id {change.Id} already exists.");
                    case ChangeKind.Modified when !ids.Contains(change.Id):
                        throw new KeyNotFoundException($"{name} with Id {change.Id} not found for update.");
                    case ChangeKind.Deleted when !ids.Remove(change.Id):
                        throw new KeyNotFoundException($"{name} with Id {change.Id} not found for delete.");
                }
            }

            // 2) Apply.
            foreach (PendingChange change in _tracker.Changes)
            {
                Dictionary<int, IEntity> table = TableFor(change.EntityType);
                if (change.Kind == ChangeKind.Deleted)
                    table.Remove(change.Id);
                else
                    table[change.Id] = change.Entity!;
            }

            int count = _tracker.Changes.Count;
            _tracker.Clear();
            return count;
        }

        public void DiscardChanges() => _tracker.Clear();

        public void Dispose()
        {
            _tracker.Clear();     // unsaved changes are dropped, like disposing a DbContext
            _disposed = true;
            GC.SuppressFinalize(this);
        }

        private Dictionary<int, IEntity> TableFor(Type type) =>
            type == typeof(Student) ? _database.Table<Student>() : _database.Table<Course>();
    }

    public static class RepositoryDemo
    {
        public static void Run()
        {
            var db = new InMemoryDatabase();
            using (IUnitOfWork uow = new UnitOfWork(db))
            {
                uow.Students.Add(new Student(1, "Asha", "asha@uni.edu"));
                uow.Students.Add(new Student(2, "Ravi", "ravi@uni.edu"));
                uow.Courses.Add(new Course(101, "C# Fundamentals", 4));
                uow.Courses.Add(new Course(102, "Design Patterns", 3));
                Console.WriteLine($"Before Save: {uow.Students.GetAll().Count()} students (changes are only staged)");
                Console.WriteLine($"Save() wrote {uow.Save()} changes");

                uow.Students.Update(new Student(2, "Ravi Kumar", "ravi@uni.edu"));
                uow.Courses.Delete(102);
                Console.WriteLine($"Save() wrote {uow.Save()} changes");

                foreach (Student s in uow.Students.GetAll())
                    Console.WriteLine($"  Student {s.Id}: {s.Name} <{s.Email}>");
                foreach (Course c in uow.Courses.GetAll())
                    Console.WriteLine($"  Course  {c.Id}: {c.Title} ({c.Credits} credits)");

                uow.Students.Add(new Student(1, "Duplicate", "dup@uni.edu"));
                try
                {
                    uow.Save();
                }
                catch (InvalidOperationException ex)
                {
                    Console.WriteLine($"Save rejected, nothing written: {ex.Message}");
                    uow.DiscardChanges();
                }
            }
        }
    }
}

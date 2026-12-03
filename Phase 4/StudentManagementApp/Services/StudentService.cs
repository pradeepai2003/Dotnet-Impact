// Task 4.3 - Service = ALL business rules for students. The primary tested unit.
using StudentManagementApp.Data;
using StudentManagementApp.Models;

namespace StudentManagementApp.Services
{
    // What the user typed. Age is int? because the view could not parse it (e.g. "abc");
    // deciding whether that is acceptable is a business rule, so the service decides.
    public record StudentRequest(string? Name, int? Age, string? RollNumber, string? Email);

    public interface IStudentService
    {
        OperationResult<Student> AddStudent(StudentRequest request);
        IReadOnlyList<Student> GetAll();
        OperationResult<Student> GetById(int id);
        OperationResult<Student> UpdateStudent(int id, StudentRequest request);
        OperationResult DeleteStudent(int id);
    }

    public class StudentService : IStudentService
    {
        private const string EntityType = "Student";
        private readonly IRepository<Student> _repository;
        private readonly ITransactionLog _log;

        public StudentService(IRepository<Student> repository, ITransactionLog log)
        {
            _repository = repository ?? throw new ArgumentNullException(nameof(repository));
            _log = log ?? throw new ArgumentNullException(nameof(log));
        }

        public OperationResult<Student> AddStudent(StudentRequest request)
        {
            List<string> errors = Validate(request, existingId: null);
            if (errors.Count > 0)
                return OperationResult<Student>.Fail("Student was not added.", errors);

            Student saved = _repository.Add(ToStudent(request));
            _log.Record("ADD", EntityType, saved.Id, Describe(saved));
            return OperationResult<Student>.Ok(saved, $"Student {saved.Name} added with Id {saved.Id}.");
        }

        public IReadOnlyList<Student> GetAll() => _repository.GetAll().ToList();

        public OperationResult<Student> GetById(int id)
        {
            Student? student = _repository.GetById(id);
            return student is null
                ? OperationResult<Student>.Fail(NotFound(id))
                : OperationResult<Student>.Ok(student, $"Found student {student.Name}.");
        }

        public OperationResult<Student> UpdateStudent(int id, StudentRequest request)
        {
            Student? existing = _repository.GetById(id);
            if (existing is null)
                return OperationResult<Student>.Fail(NotFound(id));

            List<string> errors = Validate(request, existingId: id);
            if (errors.Count > 0)
                return OperationResult<Student>.Fail("Student was not updated.", errors);

            Student updated = ToStudent(request);
            updated.Id = id;
            if (!_repository.Update(updated))
                return OperationResult<Student>.Fail(NotFound(id));   // removed between the check and the write

            _log.Record("UPDATE", EntityType, id, $"{Describe(existing)} -> {Describe(updated)}");
            return OperationResult<Student>.Ok(updated, $"Student {id} updated.");
        }

        public OperationResult DeleteStudent(int id)
        {
            Student? existing = _repository.GetById(id);
            if (existing is null || !_repository.Delete(id))
                return OperationResult.Fail(NotFound(id));

            _log.Record("DELETE", EntityType, id, Describe(existing));
            return OperationResult.Ok($"Student {existing.Name} deleted.");
        }

        // ---- Business rules: every rule lives here, and all failures are reported together ----
        private List<string> Validate(StudentRequest request, int? existingId)
        {
            ArgumentNullException.ThrowIfNull(request);
            var errors = new List<string>();

            if (string.IsNullOrWhiteSpace(request.Name))
                errors.Add("Name is required.");

            if (request.Age is null || !Student.IsValidAge(request.Age.Value))
                errors.Add($"Age must be a whole number between {Student.MinAge} and {Student.MaxAge}.");

            if (string.IsNullOrWhiteSpace(request.RollNumber))
                errors.Add("Roll number is required.");
            else if (_repository.GetAll().Any(s => s.Id != existingId &&
                         string.Equals(s.RollNumber, request.RollNumber.Trim(), StringComparison.OrdinalIgnoreCase)))
                errors.Add($"Roll number {request.RollNumber.Trim()} already exists.");

            if (string.IsNullOrWhiteSpace(request.Email) || !request.Email.Contains('@'))
                errors.Add("A valid email address is required.");

            return errors;
        }

        private static Student ToStudent(StudentRequest r) => new()
        {
            Name = r.Name!.Trim(),
            Age = r.Age!.Value,
            RollNumber = r.RollNumber!.Trim().ToUpperInvariant(),
            Email = r.Email!.Trim()
        };

        private static string Describe(Student s) => $"{s.Name}, {s.Age}, {s.RollNumber}, {s.Email}";

        private static string NotFound(int id) => $"Student with Id {id} was not found.";
    }
}

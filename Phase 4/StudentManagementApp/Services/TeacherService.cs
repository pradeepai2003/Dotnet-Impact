// Task 4.10 (stretch) - Teacher service: same shape and result signals as StudentService.
using StudentManagementApp.Data;
using StudentManagementApp.Models;

namespace StudentManagementApp.Services
{
    public record TeacherRequest(string? Name, string? Email, string? Designation);

    public interface ITeacherService
    {
        OperationResult<Teacher> AddTeacher(TeacherRequest request);
        IReadOnlyList<Teacher> GetAll();
        OperationResult<Teacher> GetById(int id);
        OperationResult<Teacher> UpdateTeacher(int id, TeacherRequest request);
        OperationResult DeleteTeacher(int id);
    }

    public class TeacherService : ITeacherService
    {
        private const string EntityType = "Teacher";
        private readonly IRepository<Teacher> _repository;
        private readonly ITransactionLog _log;

        public TeacherService(IRepository<Teacher> repository, ITransactionLog log)
        {
            _repository = repository ?? throw new ArgumentNullException(nameof(repository));
            _log = log ?? throw new ArgumentNullException(nameof(log));
        }

        public OperationResult<Teacher> AddTeacher(TeacherRequest request)
        {
            List<string> errors = Validate(request, existingId: null);
            if (errors.Count > 0)
                return OperationResult<Teacher>.Fail("Teacher was not added.", errors);

            Teacher saved = _repository.Add(ToTeacher(request));
            _log.Record("ADD", EntityType, saved.Id, Describe(saved));
            return OperationResult<Teacher>.Ok(saved, $"Teacher {saved.Name} added with Id {saved.Id}.");
        }

        public IReadOnlyList<Teacher> GetAll() => _repository.GetAll().ToList();

        public OperationResult<Teacher> GetById(int id)
        {
            Teacher? teacher = _repository.GetById(id);
            return teacher is null
                ? OperationResult<Teacher>.Fail(NotFound(id))
                : OperationResult<Teacher>.Ok(teacher, $"Found teacher {teacher.Name}.");
        }

        public OperationResult<Teacher> UpdateTeacher(int id, TeacherRequest request)
        {
            Teacher? existing = _repository.GetById(id);
            if (existing is null)
                return OperationResult<Teacher>.Fail(NotFound(id));

            List<string> errors = Validate(request, existingId: id);
            if (errors.Count > 0)
                return OperationResult<Teacher>.Fail("Teacher was not updated.", errors);

            Teacher updated = ToTeacher(request);
            updated.Id = id;
            if (!_repository.Update(updated))
                return OperationResult<Teacher>.Fail(NotFound(id));

            _log.Record("UPDATE", EntityType, id, $"{Describe(existing)} -> {Describe(updated)}");
            return OperationResult<Teacher>.Ok(updated, $"Teacher {id} updated.");
        }

        public OperationResult DeleteTeacher(int id)
        {
            Teacher? existing = _repository.GetById(id);
            if (existing is null || !_repository.Delete(id))
                return OperationResult.Fail(NotFound(id));

            _log.Record("DELETE", EntityType, id, Describe(existing));
            return OperationResult.Ok($"Teacher {existing.Name} deleted.");
        }

        private List<string> Validate(TeacherRequest request, int? existingId)
        {
            ArgumentNullException.ThrowIfNull(request);
            var errors = new List<string>();

            if (string.IsNullOrWhiteSpace(request.Name))
                errors.Add("Name is required.");

            if (string.IsNullOrWhiteSpace(request.Email) || !request.Email.Contains('@'))
                errors.Add("A valid email address is required.");
            else if (_repository.GetAll().Any(t => t.Id != existingId &&
                         string.Equals(t.Email, request.Email.Trim(), StringComparison.OrdinalIgnoreCase)))
                errors.Add($"Email {request.Email.Trim()} is already used by another teacher.");

            if (string.IsNullOrWhiteSpace(request.Designation))
                errors.Add("Designation is required.");

            return errors;
        }

        private static Teacher ToTeacher(TeacherRequest r) => new()
        {
            Name = r.Name!.Trim(),
            Email = r.Email!.Trim(),
            Designation = r.Designation!.Trim()
        };

        private static string Describe(Teacher t) => $"{t.Name}, {t.Email}, {t.Designation}";

        private static string NotFound(int id) => $"Teacher with Id {id} was not found.";
    }
}

// Task 4.4 - A clear success/failure signal for every service method.
namespace StudentManagementApp.Services
{
    /*
     * WHY A RESULT OBJECT (and not bool or exceptions)?
     *  - bool says THAT something failed but not WHY; the user needs "Roll number CS101 already exists".
     *  - Exceptions are for unexpected, exceptional situations. A duplicate roll number or a typo in
     *    the age is a normal, expected outcome of user input, so throwing would mean using try/catch
     *    as control flow in the controller (slow, noisy, easy to forget).
     *  - A result object makes failure part of the method's return type: the caller CANNOT miss it,
     *    it carries every validation message at once, and on success it carries the saved entity
     *    (with its new Id).
     * Exceptions are still used for programmer errors (e.g. a null request -> ArgumentNullException).
     */
    public class OperationResult
    {
        private readonly List<string> _errors;

        protected OperationResult(bool success, string message, IEnumerable<string>? errors)
        {
            Success = success;
            Message = message;
            _errors = errors?.ToList() ?? new List<string>();
        }

        public bool Success { get; }
        public string Message { get; }
        public IReadOnlyList<string> Errors => _errors.AsReadOnly();

        public static OperationResult Ok(string message) => new(true, message, null);

        public static OperationResult Fail(string message, IEnumerable<string>? errors = null) =>
            new(false, message, errors);
    }

    public sealed class OperationResult<T> : OperationResult
    {
        private OperationResult(bool success, string message, T? value, IEnumerable<string>? errors)
            : base(success, message, errors) => Value = value;

        // Set only when Success is true.
        public T? Value { get; }

        public static OperationResult<T> Ok(T value, string message) => new(true, message, value, null);

        public static new OperationResult<T> Fail(string message, IEnumerable<string>? errors = null) =>
            new(false, message, default, errors);
    }
}

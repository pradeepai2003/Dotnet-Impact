// Task 3.12 - Custom attribute + reflection-based validator.
using System.Reflection;

namespace TplReflectionAttributes.Attributes
{
    /*
     * An attribute is just metadata baked into the assembly; it does nothing on its own.
     * Code (here MaxLengthValidator, in ASP.NET Core the model binder) reads it via reflection.
     * Naming: class "MaxLengthNoAttribute" is written as [MaxLengthNo(...)] - the suffix is optional.
     */
    [AttributeUsage(AttributeTargets.Property, AllowMultiple = false, Inherited = true)]
    public sealed class MaxLengthNoAttribute : Attribute
    {
        public int Length { get; }
        public string? ErrorMessage { get; set; }    // optional named argument

        public MaxLengthNoAttribute(int length)
        {
            if (length <= 0) throw new ArgumentOutOfRangeException(nameof(length));
            Length = length;
        }
    }

    public class User
    {
        [MaxLengthNo(10)]
        public string Name { get; set; } = string.Empty;

        [MaxLengthNo(25, ErrorMessage = "Email is too long")]
        public string? Email { get; set; }

        public string? Bio { get; set; }          // no attribute -> never checked

        public int Age { get; set; }
    }

    public record ValidationWarning(string Property, int Limit, int ActualLength, string Message);

    public static class MaxLengthValidator
    {
        public static IReadOnlyList<ValidationWarning> Validate(object target)
        {
            ArgumentNullException.ThrowIfNull(target);
            var warnings = new List<ValidationWarning>();

            foreach (PropertyInfo property in target.GetType().GetProperties())
            {
                var attribute = property.GetCustomAttribute<MaxLengthNoAttribute>();
                if (attribute is null || property.PropertyType != typeof(string))
                    continue;

                if (property.GetValue(target) is string value && value.Length > attribute.Length)
                {
                    string message = attribute.ErrorMessage
                        ?? $"{property.Name} exceeds max length {attribute.Length} (was {value.Length})";
                    warnings.Add(new ValidationWarning(property.Name, attribute.Length, value.Length, message));
                }
            }
            return warnings;
        }

        public static bool IsValid(object target) => Validate(target).Count == 0;

        public static void ValidateAndWarn(object target)
        {
            IReadOnlyList<ValidationWarning> warnings = Validate(target);
            if (warnings.Count == 0)
                Console.WriteLine($"  {target.GetType().Name} is valid");
            foreach (ValidationWarning w in warnings)
                Console.WriteLine($"  WARNING: {w.Message}");
        }
    }

    public static class AttributeDemo
    {
        public static void Run()
        {
            MaxLengthValidator.ValidateAndWarn(new User { Name = "Asha", Email = "asha@mail.com" });
            MaxLengthValidator.ValidateAndWarn(new User
            {
                Name = "Pradeep Kumar Sekar",
                Email = "a.very.long.email.address@example.com",
                Bio = new string('x', 500)
            });
        }
    }
}

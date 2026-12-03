// Task 4.1 - Model = data only. No Console, no List, no business rules beyond guarding its own state.
namespace StudentManagementApp.Models
{
    public class Student : IEntity
    {
        public const int MinAge = 5;
        public const int MaxAge = 100;

        private int _age = MinAge;

        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string RollNumber { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;

        // Property validation: the model can never hold an out-of-range age,
        // even if some code bypasses the service.
        public int Age
        {
            get => _age;
            set
            {
                if (value < MinAge || value > MaxAge)
                    throw new ArgumentOutOfRangeException(nameof(Age), value,
                        $"Age must be between {MinAge} and {MaxAge}.");
                _age = value;
            }
        }

        public static bool IsValidAge(int age) => age >= MinAge && age <= MaxAge;
    }
}

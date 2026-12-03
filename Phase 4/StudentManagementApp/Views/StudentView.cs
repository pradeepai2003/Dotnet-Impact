// Task 4.5 - View = console rendering only. No business rules: it never decides whether data is
// valid, never touches the repository, and never calls the service. It only shows what it is given
// and returns what the user typed.
using System.Globalization;
using StudentManagementApp.Models;
using StudentManagementApp.Services;

namespace StudentManagementApp.Views
{
    public class StudentView
    {
        public string? ShowMenu()
        {
            Console.WriteLine();
            Console.WriteLine("===== Student Management =====");
            Console.WriteLine("1. List students");
            Console.WriteLine("2. View student by Id");
            Console.WriteLine("3. Add student");
            Console.WriteLine("4. Update student");
            Console.WriteLine("5. Delete student");
            Console.WriteLine("0. Back");
            return ConsoleUi.Prompt("Choose an option");
        }

        public void PrintStudents(IReadOnlyList<Student> students)
        {
            if (students.Count == 0)
            {
                Console.WriteLine("No students found.");
                return;
            }

            ConsoleUi.PrintTable(
                new[] { "Id", "Name", "Age", "Roll No", "Email" },
                students.Select(s => new[]
                {
                    s.Id.ToString(CultureInfo.InvariantCulture), s.Name,
                    s.Age.ToString(CultureInfo.InvariantCulture), s.RollNumber, s.Email
                }));
            Console.WriteLine($"{students.Count} student(s).");
        }

        public void PrintStudent(Student student) => PrintStudents(new[] { student });

        // Collects raw input. An unparsable age becomes null; the SERVICE decides if that is an error.
        public StudentRequest PromptForStudent()
        {
            string? name = ConsoleUi.Prompt("Name");
            int? age = ConsoleUi.PromptInt("Age");
            string? roll = ConsoleUi.Prompt("Roll number");
            string? email = ConsoleUi.Prompt("Email");
            return new StudentRequest(name, age, roll, email);
        }

        public int? PromptForId(string action) => ConsoleUi.PromptInt($"Enter the student Id to {action}");

        public void ShowResult(OperationResult result)
        {
            Console.WriteLine(result.Success ? $"[OK] {result.Message}" : $"[ERROR] {result.Message}");
            foreach (string error in result.Errors)
                Console.WriteLine($"   - {error}");
        }

        public void ShowInvalidId() => Console.WriteLine("[ERROR] Please enter a numeric Id.");

        public void ShowInvalidChoice(string? choice) => Console.WriteLine($"'{choice}' is not a valid option.");

        public void ShowMessage(string message) => Console.WriteLine(message);
    }
}

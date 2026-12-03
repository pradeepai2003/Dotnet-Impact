// Task 4.10 - Teacher view: presentation only, same shape as StudentView.
using System.Globalization;
using StudentManagementApp.Models;
using StudentManagementApp.Services;

namespace StudentManagementApp.Views
{
    public class TeacherView
    {
        public string? ShowMenu()
        {
            Console.WriteLine();
            Console.WriteLine("===== Teacher Management =====");
            Console.WriteLine("1. List teachers");
            Console.WriteLine("2. View teacher by Id");
            Console.WriteLine("3. Add teacher");
            Console.WriteLine("4. Update teacher");
            Console.WriteLine("5. Delete teacher");
            Console.WriteLine("0. Back");
            return ConsoleUi.Prompt("Choose an option");
        }

        public void PrintTeachers(IReadOnlyList<Teacher> teachers)
        {
            if (teachers.Count == 0)
            {
                Console.WriteLine("No teachers found.");
                return;
            }

            ConsoleUi.PrintTable(
                new[] { "Id", "Name", "Email", "Designation" },
                teachers.Select(t => new[] { t.Id.ToString(CultureInfo.InvariantCulture), t.Name, t.Email, t.Designation }));
            Console.WriteLine($"{teachers.Count} teacher(s).");
        }

        public void PrintTeacher(Teacher teacher) => PrintTeachers(new[] { teacher });

        public TeacherRequest PromptForTeacher()
        {
            string? name = ConsoleUi.Prompt("Name");
            string? email = ConsoleUi.Prompt("Email");
            string? designation = ConsoleUi.Prompt("Designation");
            return new TeacherRequest(name, email, designation);
        }

        public int? PromptForId(string action) => ConsoleUi.PromptInt($"Enter the teacher Id to {action}");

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

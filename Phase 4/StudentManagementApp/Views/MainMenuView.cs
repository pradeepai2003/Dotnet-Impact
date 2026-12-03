// Main menu + transaction log rendering (Tasks 4.9 and 4.10).
using System.Globalization;
using StudentManagementApp.Services;

namespace StudentManagementApp.Views
{
    public class MainMenuView
    {
        public string? ShowMenu()
        {
            Console.WriteLine();
            Console.WriteLine("========== School Console App ==========");
            Console.WriteLine("1. Manage students");
            Console.WriteLine("2. Manage teachers");
            Console.WriteLine("3. View transaction log");
            Console.WriteLine("0. Exit");
            return ConsoleUi.Prompt("Choose an option");
        }

        public void ShowTransactionLog(IReadOnlyList<TransactionEntry> entries)
        {
            if (entries.Count == 0)
            {
                Console.WriteLine("Transaction log is empty.");
                return;
            }

            ConsoleUi.PrintTable(
                new[] { "#", "Time", "Action", "Entity", "Id", "Details" },
                entries.Select(e => new[]
                {
                    e.Sequence.ToString(CultureInfo.InvariantCulture),
                    e.Timestamp.ToString("HH:mm:ss", CultureInfo.InvariantCulture),
                    e.Action, e.EntityType, e.EntityId.ToString(CultureInfo.InvariantCulture), e.Details
                }));
        }

        public void ShowInvalidChoice(string? choice) => Console.WriteLine($"'{choice}' is not a valid option.");

        public void ShowGoodbye() => Console.WriteLine("Goodbye!");
    }
}

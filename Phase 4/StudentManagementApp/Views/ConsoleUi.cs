// Shared presentation helpers used by every view: reading a line and drawing a text table.
namespace StudentManagementApp.Views
{
    public static class ConsoleUi
    {
        // Returns null when input has ended (Ctrl+Z / end of a piped script).
        public static string? Prompt(string label)
        {
            Console.Write($"{label}: ");
            return Console.ReadLine();
        }

        public static int? PromptInt(string label) =>
            int.TryParse(Prompt(label), out int value) ? value : null;

        // Draws  +----+------+  style tables; column widths fit the longest cell.
        public static void PrintTable(string[] headers, IEnumerable<string[]> rows)
        {
            List<string[]> data = rows.ToList();
            int[] widths = headers
                .Select((h, i) => data.Select(r => r[i].Length).Append(h.Length).Max())
                .ToArray();

            string border = "+" + string.Join("+", widths.Select(w => new string('-', w + 2))) + "+";
            string Line(string[] cells) => "| " + string.Join(" | ", cells.Select((c, i) => c.PadRight(widths[i]))) + " |";

            Console.WriteLine(border);
            Console.WriteLine(Line(headers));
            Console.WriteLine(border);
            foreach (string[] row in data)
                Console.WriteLine(Line(row));
            Console.WriteLine(border);
        }
    }
}

// Task 3.13a - Interface vs abstract class, with one scenario favouring each.
namespace InterfaceStaticSorting.InterfaceVsAbstract
{
    /*
     * INTERFACE vs ABSTRACT CLASS
     * -------------------------------------------------------------------------------------------
     *               | Interface                              | Abstract class
     * --------------+----------------------------------------+-----------------------------------
     * Inheritance   | A class can implement MANY interfaces; | A class can inherit only ONE class
     *               | structs can implement them too.        | (single inheritance); no structs.
     * State         | No instance fields (only static        | Can hold fields / shared state
     *               | members and properties w/o backing).   | that every subclass inherits.
     * Constructors  | None - cannot be instantiated and has  | Yes (usually protected) - runs
     *               | no construction logic.                 | shared setup / enforces invariants.
     * Versioning    | Adding a member breaks every           | Adding a non-abstract (virtual)
     *               | implementer, unless it is a C# 8       | member is safe - subclasses
     *               | default interface method.              | inherit the default implementation.
     * Access        | Members are public by default.         | Any access modifier (protected!).
     * Meaning       | "CAN-DO" capability (IComparable,      | "IS-A" family with shared code
     *               | IDisposable) across unrelated types.   | (Stream, DbContext).
     * -------------------------------------------------------------------------------------------
     */

    // ---------- Scenario favouring an INTERFACE ----------
    // Unrelated types (a document, an employee, a photo) all need to be "exportable".
    // They already have different base classes, so only an interface can give them a
    // common capability - a class can't inherit from two base classes.
    public interface IExportable
    {
        string Export();

        // C# 8 default interface method: added later without breaking existing implementers.
        string ExportFileName() => $"{GetType().Name.ToLowerInvariant()}.txt";
    }

    public class Document : IExportable
    {
        public string Title { get; init; } = "Untitled";
        public string Export() => $"DOC:{Title}";
    }

    public class Photo : IExportable
    {
        public int Width { get; init; }
        public int Height { get; init; }
        public string Export() => $"IMG:{Width}x{Height}";
        public string ExportFileName() => "photo.png";   // overrides the default
    }

    // ---------- Scenario favouring an ABSTRACT CLASS ----------
    // Every report shares state (title, generated time), construction rules (title required)
    // and a fixed algorithm (header -> body -> footer). Only the body differs. An abstract
    // class holds the shared state + ctor + template; subclasses fill in one step.
    public abstract class Report
    {
        private static int _generatedCount;    // shared state across all reports

        public string Title { get; }
        public static int GeneratedCount => _generatedCount;

        protected Report(string title)
        {
            if (string.IsNullOrWhiteSpace(title))
                throw new ArgumentException("Title is required.", nameof(title));
            Title = title;
        }

        public string Generate()
        {
            Interlocked.Increment(ref _generatedCount);
            return $"== {Title} ==\n{BuildBody()}\n-- end --";
        }

        protected abstract string BuildBody();
    }

    public class SalesReport : Report
    {
        private readonly decimal _total;
        public SalesReport(decimal total) : base("Sales") => _total = total;
        protected override string BuildBody() => $"Total sales: {_total:0.00}";
    }

    public class AttendanceReport : Report
    {
        private readonly int _present, _total;

        public AttendanceReport(int present, int total) : base("Attendance")
        {
            _present = present;
            _total = total;
        }

        protected override string BuildBody() => $"Present: {_present}/{_total}";
    }

    public static class ComparisonDemo
    {
        public static void Run()
        {
            IExportable[] exportables = { new Document { Title = "Plan" }, new Photo { Width = 800, Height = 600 } };
            foreach (IExportable e in exportables)
                Console.WriteLine($"  {e.ExportFileName(),-14} {e.Export()}");

            Report[] reports = { new SalesReport(12_500m), new AttendanceReport(18, 20) };
            foreach (Report r in reports)
                Console.WriteLine(r.Generate());
        }
    }
}

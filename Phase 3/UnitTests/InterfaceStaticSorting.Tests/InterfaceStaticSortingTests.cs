using InterfaceStaticSorting.InterfaceVsAbstract;
using InterfaceStaticSorting.Sorting;
using InterfaceStaticSorting.StaticVsInstance;

namespace InterfaceStaticSorting.Tests
{
    // Task 3.13a - Interface vs abstract class
    public class InterfaceVsAbstractTests
    {
        [Fact]
        public void Interface_DefaultMethod_UsedUnlessOverridden()
        {
            IExportable doc = new Document { Title = "Plan" };
            IExportable photo = new Photo { Width = 4, Height = 3 };

            Assert.Equal("document.txt", doc.ExportFileName());
            Assert.Equal("photo.png", photo.ExportFileName());
            Assert.Equal("DOC:Plan", doc.Export());
            Assert.Equal("IMG:4x3", photo.Export());
            Assert.Equal("DOC:Untitled", new Document().Export());
        }

        [Fact]
        public void AbstractReport_SharesTemplateAndCountsGenerations()
        {
            int before = Report.GeneratedCount;

            string sales = ConsoleCapture.WithCulture(() => new SalesReport(99.5m).Generate());
            string attendance = new AttendanceReport(3, 4).Generate();

            Assert.Equal("== Sales ==\nTotal sales: 99.50\n-- end --", sales);
            Assert.Equal("== Attendance ==\nPresent: 3/4\n-- end --", attendance);
            Assert.True(Report.GeneratedCount >= before + 2);
        }

        [Fact]
        public void AbstractReport_ConstructorEnforcesTitle()
        {
            Assert.Throws<ArgumentException>(() => new UntitledReport());
        }

        private sealed class UntitledReport : Report
        {
            public UntitledReport() : base(" ") { }
            protected override string BuildBody() => "";
        }

        [Fact]
        public void Report_IsAbstract_IExportable_IsInterface()
        {
            Assert.True(typeof(Report).IsAbstract);
            Assert.True(typeof(IExportable).IsInterface);
        }

        [Fact]
        public void ComparisonDemo_Run_ShowsBothScenarios()
        {
            string output = ConsoleCapture.Run(ComparisonDemo.Run);

            Assert.Contains("document.txt", output);
            Assert.Contains("photo.png", output);
            Assert.Contains("== Sales ==", output);
            Assert.Contains("Present: 18/20", output);
        }
    }

    // Task 3.13b - static MathHelper vs instance OrderProcessor
    public class MathHelperTests
    {
        [Theory]
        [InlineData(0, 1)]
        [InlineData(1, 1)]
        [InlineData(2, 2)]
        [InlineData(5, 120)]
        [InlineData(10, 3_628_800)]
        [InlineData(20, 2_432_902_008_176_640_000)]
        public void Factorial_KnownValues(int n, long expected)
        {
            Assert.Equal(expected, MathHelper.Factorial(n));
        }

        [Theory]
        [InlineData(-1)]
        [InlineData(-10)]
        [InlineData(21)]
        public void Factorial_OutOfRange_Throws(int n)
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => MathHelper.Factorial(n));
        }

        [Theory]
        [InlineData(2)]
        [InlineData(3)]
        [InlineData(5)]
        [InlineData(7)]
        [InlineData(29)]
        [InlineData(97)]
        [InlineData(7919)]
        [InlineData(2_147_483_647)]   // int.MaxValue is prime; checks the overflow-safe loop
        public void IsPrime_Primes_ReturnTrue(int n)
        {
            Assert.True(MathHelper.IsPrime(n));
        }

        [Theory]
        [InlineData(-7)]
        [InlineData(-1)]
        [InlineData(0)]
        [InlineData(1)]
        [InlineData(4)]
        [InlineData(9)]
        [InlineData(25)]
        [InlineData(49)]
        [InlineData(91)]
        [InlineData(7917)]
        public void IsPrime_NonPrimes_ReturnFalse(int n)
        {
            Assert.False(MathHelper.IsPrime(n));
        }

        [Theory]
        [InlineData(48, 18, 6)]
        [InlineData(18, 48, 6)]
        [InlineData(17, 5, 1)]
        [InlineData(0, 9, 9)]
        [InlineData(9, 0, 9)]
        [InlineData(0, 0, 0)]
        [InlineData(1, 1, 1)]
        [InlineData(-48, 18, 6)]
        [InlineData(-48, -18, 6)]
        public void GCD_EdgeCases(int a, int b, int expected)
        {
            Assert.Equal(expected, MathHelper.GCD(a, b));
        }

        [Fact]
        public void MathHelper_IsStaticClass()
        {
            Assert.True(typeof(MathHelper).IsAbstract && typeof(MathHelper).IsSealed);
        }
    }

    public class OrderProcessorTests
    {
        [Fact]
        public void EachInstance_KeepsItsOwnState()
        {
            var asha = new OrderProcessor("Asha", 0.10m);
            var ravi = new OrderProcessor("Ravi");
            asha.AddLine("Book", 400m, 2);
            ravi.AddLine("Pen", 20m, 5);

            Assert.Equal((800m, 720m), (asha.Subtotal, asha.Total));
            Assert.Equal((100m, 100m), (ravi.Subtotal, ravi.Total));
            Assert.Single(asha.Lines);
            Assert.Single(ravi.Lines);
        }

        [Fact]
        public void Process_MarksProcessed_AndBlocksMoreLines()
        {
            var order = new OrderProcessor("Asha");
            order.AddLine("Book", 10m, 1);

            string summary = ConsoleCapture.WithCulture(order.Process);

            Assert.Equal("Asha: 1 line(s), total 10.00", summary);
            Assert.True(order.IsProcessed);
            Assert.Throws<InvalidOperationException>(() => order.AddLine("More", 1m, 1));
        }

        [Fact]
        public void Process_EmptyOrder_Throws()
        {
            Assert.Throws<InvalidOperationException>(() => new OrderProcessor("A").Process());
        }

        [Theory]
        [InlineData(-0.1)]
        [InlineData(1.1)]
        public void Constructor_InvalidDiscount_Throws(double rate)
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new OrderProcessor("A", (decimal)rate));
        }

        [Fact]
        public void AddLine_NonPositiveQuantity_Throws()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new OrderProcessor("A").AddLine("x", 1m, 0));
        }

        [Fact]
        public void StaticVsInstanceDemo_Run_PrintsBoth()
        {
            string output = ConsoleCapture.Run(StaticVsInstanceDemo.Run);

            Assert.Contains("5! = 120, IsPrime(97) = True, GCD(48, 18) = 6", output);
            Assert.Contains("Asha: 1 line(s), total 720.00", output);
            Assert.Contains("Ravi: 1 line(s), total 100.00", output);
        }
    }

    // Task 3.14 - IComparable / IComparer
    public class EmployeeSortingTests
    {
        [Fact]
        public void DefaultSort_OrdersBySalary()
        {
            List<Employee> employees = EmployeeSortDemo.SampleEmployees();
            Assert.Equal(10, employees.Count);

            employees.Sort();

            Assert.Equal(employees.Select(e => e.Salary).OrderBy(s => s), employees.Select(e => e.Salary));
            Assert.Equal("Arjun", employees[0].Name);
            Assert.Equal("Kiran", employees[^1].Name);
        }

        [Fact]
        public void NameComparer_OrdersByName()
        {
            List<Employee> employees = EmployeeSortDemo.SampleEmployees();

            employees.Sort(new EmployeeNameComparer());

            Assert.Equal(
                new[] { "Arjun", "Asha", "Bala", "Divya", "Kiran", "Lakshmi", "Meena", "Ravi", "Sneha", "Vikram" },
                employees.Select(e => e.Name));
        }

        [Fact]
        public void CompareTo_HandlesNullAndEquality()
        {
            var a = new Employee(1, "A", 100m);
            var b = new Employee(2, "B", 100m);
            var c = new Employee(3, "C", 200m);

            Assert.True(a.CompareTo(null) > 0);
            Assert.Equal(0, a.CompareTo(b));
            Assert.True(a.CompareTo(c) < 0);
            Assert.True(c.CompareTo(a) > 0);
        }

        [Fact]
        public void NameComparer_HandlesNullsSameRefAndCase()
        {
            var comparer = new EmployeeNameComparer();
            var asha = new Employee(1, "asha", 1m);
            var ASHA = new Employee(2, "ASHA", 2m);

            Assert.Equal(0, comparer.Compare(asha, asha));
            Assert.Equal(0, comparer.Compare(null, null));
            Assert.True(comparer.Compare(null, asha) < 0);
            Assert.True(comparer.Compare(asha, null) > 0);
            Assert.Equal(0, comparer.Compare(asha, ASHA));
        }

        [Fact]
        public void Employee_ToString()
        {
            Assert.Equal("Asha (72000)", new Employee(2, "Asha", 72_000m).ToString());
        }

        [Fact]
        public void EmployeeSortDemo_Run_PrintsBothOrders()
        {
            string[] lines = ConsoleCapture.Lines(ConsoleCapture.Run(EmployeeSortDemo.Run));

            Assert.StartsWith("By salary : Arjun (39000), Bala (45000)", lines[0]);
            Assert.StartsWith("By name   : Arjun (39000), Asha (72000)", lines[1]);
        }

        [Fact]
        public void Main_RunsAllTasks()
        {
            string output = ConsoleCapture.Run(() => Program.Main(Array.Empty<string>()));

            Assert.Contains("=== Task 3.13: Interface vs Abstract", output);
            Assert.Contains("=== Task 3.13: Static vs Instance", output);
            Assert.Contains("=== Task 3.14", output);
        }

        [Fact]
        public void PatternsMd_LinksEveryPatternToAFuturePhase()
        {
            string path = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory,
                "..", "..", "..", "..", "..", "PATTERNS.md"));
            string[] rows = File.ReadAllLines(path).Where(l => l.StartsWith("| **")).ToArray();

            foreach (string pattern in new[] { "Repository", "Unit of Work", "Strategy", "Observer", "Factory", "Singleton", "Adapter", "Facade" })
                Assert.Contains(rows, r => r.Contains($"**{pattern}") && r.Contains("**Phase "));
        }
    }
}

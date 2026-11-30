using TplReflectionAttributes.Attributes;
using TplReflectionAttributes.Reflection;
using TplReflectionAttributes.Tpl;

namespace TplReflectionAttributes.Tests
{
    // Task 3.10 - TPL
    public class ParallelBenchmarkTests
    {
        private static readonly ParallelBenchmark Small = new(20, TimeSpan.FromMilliseconds(25));

        [Fact]
        public void Defaults_Are100OperationsOf100ms()
        {
            var benchmark = new ParallelBenchmark();
            Assert.Equal(100, benchmark.Operations);
            Assert.Equal(TimeSpan.FromMilliseconds(100), benchmark.WorkDuration);
        }

        [Theory]
        [InlineData(0)]
        [InlineData(-1)]
        public void Constructor_NonPositiveOperations_Throws(int ops)
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new ParallelBenchmark(ops));
        }

        [Fact]
        public void EveryApproach_CompletesAllOperations()
        {
            IReadOnlyList<BenchmarkResult> results = Small.RunAll();

            Assert.Equal(4, results.Count);
            Assert.All(results, r => Assert.Equal(20, r.Completed));
            Assert.Equal(new[] { "Sequential foreach", "new Thread per item", "Task.Run + WaitAll", "Parallel.ForEach" },
                results.Select(r => r.Approach));
        }

        [Fact]
        public void ParallelForEach_IsMeasurablyFasterThanSequential()
        {
            BenchmarkResult sequential = Small.RunSequential();
            BenchmarkResult parallel = Small.RunParallelForEach();

            Assert.True(sequential.Elapsed >= TimeSpan.FromMilliseconds(20 * 25));
            Assert.True(parallel.Elapsed < sequential.Elapsed / 1.5,
                $"Parallel {parallel.Elapsed.TotalMilliseconds} ms vs sequential {sequential.Elapsed.TotalMilliseconds} ms");
        }

        [Fact]
        public void TplDemo_Run_PrintsEveryApproachAndSpeedup()
        {
            string output = ConsoleCapture.Run(() => TplDemo.Run(new ParallelBenchmark(8, TimeSpan.FromMilliseconds(5))));

            Assert.Contains("8 operations x 5 ms", output);
            Assert.Contains("Parallel.ForEach", output);
            Assert.Contains("speedup over sequential", output);
        }
    }

    // Task 3.11 - Reflection
    public class ReflectionTests
    {
        [Fact]
        public void DescribeProperties_ListsNamesAndTypes()
        {
            Assert.Equal(
                new[] { "Int32 InvoiceNumber", "String Customer", "Decimal Amount", "DateTime IssuedOn", "Boolean IsPaid" },
                TypeInspector.DescribeProperties(typeof(Invoice)));
        }

        [Fact]
        public void DescribeMethods_ExcludesAccessorsAndInheritedMembers()
        {
            IReadOnlyList<string> methods = TypeInspector.DescribeMethods(typeof(Invoice));

            Assert.Equal(new[] { "CalculateTax", "MarkPaid", "ToString" }, methods);
            Assert.DoesNotContain(methods, m => m.StartsWith("get_") || m.StartsWith("set_"));
        }

        [Fact]
        public void DescribeConstructors_ListsParameterLists()
        {
            Assert.Equal(
                new[] { "()", "(Int32 invoiceNumber, String customer)", "(Int32 invoiceNumber, String customer, Decimal amount)" },
                TypeInspector.DescribeConstructors(typeof(Invoice)));
        }

        [Fact]
        public void Describe_IncludesClassName()
        {
            string text = TypeInspector.Describe(typeof(Invoice));
            Assert.StartsWith("Class: Invoice (TplReflectionAttributes.Reflection.Invoice)", text);
            Assert.Contains("Constructors:", text);
        }

        [Fact]
        public void CreateAndPopulate_CreatesInstanceAndSetsPropertiesViaReflection()
        {
            object obj = TypeInspector.CreateAndPopulate(typeof(Invoice), new Dictionary<string, object?>
            {
                ["InvoiceNumber"] = 42,
                ["Customer"] = "Acme",
                ["Amount"] = 100m
            });

            var invoice = Assert.IsType<Invoice>(obj);
            Assert.Equal(42, invoice.InvoiceNumber);
            Assert.Equal("Acme", invoice.Customer);
            Assert.Equal(100m, invoice.Amount);
        }

        [Fact]
        public void CreateAndPopulate_UnknownProperty_Throws()
        {
            Assert.Throws<ArgumentException>(() => TypeInspector.CreateAndPopulate(typeof(Invoice),
                new Dictionary<string, object?> { ["Nope"] = 1 }));
        }

        [Fact]
        public void CreateAndPopulate_PrivateSetter_Throws()
        {
            var ex = Assert.Throws<ArgumentException>(() => TypeInspector.CreateAndPopulate(typeof(Invoice),
                new Dictionary<string, object?> { ["IsPaid"] = true }));
            Assert.Contains("no public setter", ex.Message);
        }

        [Fact]
        public void InvokeMethod_CallsByName()
        {
            var invoice = new Invoice(1, "A", 200m);

            Assert.Equal(36m, TypeInspector.InvokeMethod(invoice, "CalculateTax", 0.18m));
            TypeInspector.InvokeMethod(invoice, "MarkPaid");
            Assert.True(invoice.IsPaid);
            Assert.Throws<ArgumentException>(() => TypeInspector.InvokeMethod(invoice, "Missing"));
        }

        [Fact]
        public void Invoice_ToString_AndCtors()
        {
            string text = ConsoleCapture.WithCulture(() => new Invoice(7, "Zed", 12.5m).ToString());
            Assert.Equal("Invoice #7 for Zed: 12.50", text);
            Assert.Equal(0m, new Invoice(1, "x").Amount);
            Assert.Equal(DateTime.MinValue, new Invoice().IssuedOn);
        }

        [Fact]
        public void ReflectionDemo_Run_CreatesInvoicesViaReflection()
        {
            string output = ConsoleCapture.Run(ReflectionDemo.Run);

            Assert.Contains("Created via reflection: Invoice #1001 for Acme Corp: 2500.00", output);
            Assert.Contains("CalculateTax(0.18) via reflection: 450.00", output);
            Assert.Contains("Created with ctor args: Invoice #1002 for Globex: 99.50", output);
        }
    }

    // Task 3.12 - Attributes
    public class AttributeTests
    {
        [Fact]
        public void Attribute_IsAppliedToUserName_WithLimit10()
        {
            var attr = (MaxLengthNoAttribute)Attribute.GetCustomAttribute(
                typeof(User).GetProperty(nameof(User.Name))!, typeof(MaxLengthNoAttribute))!;
            Assert.Equal(10, attr.Length);
            Assert.Null(attr.ErrorMessage);
        }

        [Theory]
        [InlineData(0)]
        [InlineData(-3)]
        public void Attribute_NonPositiveLength_Throws(int length)
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new MaxLengthNoAttribute(length));
        }

        [Fact]
        public void Validate_OverLengthName_TriggersWarning()
        {
            var user = new User { Name = "Pradeep Kumar Sekar" };

            ValidationWarning warning = Assert.Single(MaxLengthValidator.Validate(user));

            Assert.Equal(("Name", 10, 19), (warning.Property, warning.Limit, warning.ActualLength));
            Assert.Equal("Name exceeds max length 10 (was 19)", warning.Message);
            Assert.False(MaxLengthValidator.IsValid(user));
        }

        [Fact]
        public void Validate_ExactlyAtLimit_IsValid()
        {
            Assert.True(MaxLengthValidator.IsValid(new User { Name = new string('a', 10) }));
        }

        [Fact]
        public void Validate_UsesCustomErrorMessage_AndSkipsNullsAndUnattributed()
        {
            var user = new User { Name = "ok", Email = new string('e', 30), Bio = new string('b', 1000) };

            ValidationWarning warning = Assert.Single(MaxLengthValidator.Validate(user));

            Assert.Equal("Email is too long", warning.Message);
            Assert.True(MaxLengthValidator.IsValid(new User { Name = "ok", Email = null }));
        }

        [Fact]
        public void Validate_IgnoresAttributeOnNonStringProperty()
        {
            Assert.Empty(MaxLengthValidator.Validate(new WrongType { Count = 999 }));
        }

        private sealed class WrongType
        {
            [MaxLengthNo(1)]
            public int Count { get; set; }
        }

        [Fact]
        public void Validate_Null_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => MaxLengthValidator.Validate(null!));
        }

        [Fact]
        public void ValidateAndWarn_PrintsWarningsOrValid()
        {
            string valid = ConsoleCapture.Run(() => MaxLengthValidator.ValidateAndWarn(new User { Name = "Asha" }));
            string invalid = ConsoleCapture.Run(() => MaxLengthValidator.ValidateAndWarn(new User { Name = "ABCDEFGHIJK" }));

            Assert.Contains("User is valid", valid);
            Assert.Contains("WARNING: Name exceeds max length 10 (was 11)", invalid);
        }

        [Fact]
        public void AttributeDemo_Run_WarnsForOverLengthValues()
        {
            string output = ConsoleCapture.Run(AttributeDemo.Run);

            Assert.Contains("User is valid", output);
            Assert.Contains("WARNING: Name exceeds max length 10 (was 19)", output);
            Assert.Contains("WARNING: Email is too long", output);
        }

        [Fact]
        public void Main_Fast_RunsAllThreeTasks()
        {
            string output = ConsoleCapture.Run(() => Program.Main(new[] { "--fast" }));

            Assert.Contains("=== Task 3.10", output);
            Assert.Contains("=== Task 3.11", output);
            Assert.Contains("=== Task 3.12", output);
            Assert.Contains("20 operations x 20 ms", output);
        }
    }
}

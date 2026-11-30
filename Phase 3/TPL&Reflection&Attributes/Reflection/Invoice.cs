// Task 3.11 - Reflection: inspect a type's members and create/modify an instance at runtime.
using System.Reflection;

namespace TplReflectionAttributes.Reflection
{
    public class Invoice
    {
        public int InvoiceNumber { get; set; }
        public string Customer { get; set; } = string.Empty;
        public decimal Amount { get; set; }
        public DateTime IssuedOn { get; set; }
        public bool IsPaid { get; private set; }

        public Invoice() { }

        public Invoice(int invoiceNumber, string customer)
        {
            InvoiceNumber = invoiceNumber;
            Customer = customer;
        }

        public Invoice(int invoiceNumber, string customer, decimal amount) : this(invoiceNumber, customer) =>
            Amount = amount;

        public decimal CalculateTax(decimal rate) => Math.Round(Amount * rate, 2);

        public void MarkPaid() => IsPaid = true;

        public override string ToString() => $"Invoice #{InvoiceNumber} for {Customer}: {Amount:0.00}";
    }

    public static class TypeInspector
    {
        // DeclaredOnly = members written on this type, not inherited from object.
        private const BindingFlags Declared =
            BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly;

        public static IReadOnlyList<string> DescribeProperties(Type type) =>
            type.GetProperties(Declared).Select(p => $"{p.PropertyType.Name} {p.Name}").ToList();

        // IsSpecialName filters out compiler-generated get_/set_ accessors.
        public static IReadOnlyList<string> DescribeMethods(Type type) =>
            type.GetMethods(Declared).Where(m => !m.IsSpecialName).Select(m => m.Name).ToList();

        public static IReadOnlyList<string> DescribeConstructors(Type type) =>
            type.GetConstructors()
                .Select(c => $"({string.Join(", ", c.GetParameters().Select(p => $"{p.ParameterType.Name} {p.Name}"))})")
                .ToList();

        public static string Describe(Type type)
        {
            var lines = new List<string> { $"Class: {type.Name} ({type.FullName})", "Properties:" };
            lines.AddRange(DescribeProperties(type).Select(p => $"  {p}"));
            lines.Add("Methods:");
            lines.AddRange(DescribeMethods(type).Select(m => $"  {m}"));
            lines.Add("Constructors:");
            lines.AddRange(DescribeConstructors(type).Select(c => $"  {c}"));
            return string.Join(Environment.NewLine, lines);
        }

        // Create an instance and set properties purely via reflection - no 'new Invoice' or '.Amount ='.
        public static object CreateAndPopulate(Type type, IDictionary<string, object?> values)
        {
            object instance = Activator.CreateInstance(type)
                ?? throw new InvalidOperationException($"Could not create {type.Name}.");

            foreach (var (name, value) in values)
            {
                PropertyInfo property = type.GetProperty(name)
                    ?? throw new ArgumentException($"{type.Name} has no property '{name}'.", nameof(values));
                if (property.SetMethod is not { IsPublic: true })
                    throw new ArgumentException($"Property '{name}' has no public setter.", nameof(values));
                property.SetValue(instance, value);
            }
            return instance;
        }

        public static object? InvokeMethod(object target, string methodName, params object?[] args)
        {
            MethodInfo method = target.GetType().GetMethod(methodName)
                ?? throw new ArgumentException($"No method '{methodName}'.", nameof(methodName));
            return method.Invoke(target, args);
        }
    }

    public static class ReflectionDemo
    {
        public static void Run()
        {
            Type type = typeof(Invoice);
            Console.WriteLine(TypeInspector.Describe(type));

            object invoice = TypeInspector.CreateAndPopulate(type, new Dictionary<string, object?>
            {
                ["InvoiceNumber"] = 1001,
                ["Customer"] = "Acme Corp",
                ["Amount"] = 2500m
            });
            Console.WriteLine($"Created via reflection: {invoice}");
            Console.WriteLine($"CalculateTax(0.18) via reflection: {TypeInspector.InvokeMethod(invoice, "CalculateTax", 0.18m)}");

            // Constructor with parameters, also via Activator.
            object second = Activator.CreateInstance(type, 1002, "Globex", 99.5m)!;
            Console.WriteLine($"Created with ctor args: {second}");
        }
    }
}

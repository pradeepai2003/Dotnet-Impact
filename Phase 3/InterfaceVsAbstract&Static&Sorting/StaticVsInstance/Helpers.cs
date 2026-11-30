// Task 3.13b - Static vs instance members.
namespace InterfaceStaticSorting.StaticVsInstance
{
    /*
     * WHY STATIC: MathHelper's methods are PURE functions - output depends only on the inputs,
     * there is no per-object state to remember, and every caller would get identical results
     * from any "instance". Creating an object would add nothing. A static class also can't be
     * instantiated or inherited, which documents that intent (like System.Math).
     */
    public static class MathHelper
    {
        public static long Factorial(int n)
        {
            if (n < 0)
                throw new ArgumentOutOfRangeException(nameof(n), "Factorial is undefined for negative numbers.");
            if (n > 20)
                throw new ArgumentOutOfRangeException(nameof(n), "Result exceeds long for n > 20.");
            long result = 1;
            for (int i = 2; i <= n; i++)
                result *= i;
            return result;   // 0! = 1! = 1
        }

        public static bool IsPrime(int n)
        {
            if (n < 2) return false;           // 0, 1 and negatives are not prime
            if (n < 4) return true;            // 2, 3
            if (n % 2 == 0 || n % 3 == 0) return false;
            for (int i = 5; (long)i * i <= n; i += 6)
                if (n % i == 0 || n % (i + 2) == 0)
                    return false;
            return true;
        }

        // Euclid's algorithm. Sign is ignored; GCD(0, 0) is defined as 0.
        public static int GCD(int a, int b)
        {
            a = Math.Abs(a);
            b = Math.Abs(b);
            while (b != 0)
                (a, b) = (b, a % b);
            return a;
        }
    }

    public record OrderLine(string Product, decimal UnitPrice, int Quantity)
    {
        public decimal Total => UnitPrice * Quantity;
    }

    /*
     * WHY INSTANCE: OrderProcessor carries STATE that differs per object - its own list of
     * lines, discount rate and processed flag. Two processors for two customers must not share
     * that data, so the methods operate on 'this' object's fields. (If these were static,
     * all callers would share one cart - a classic bug.) Instances can also be mocked or
     * swapped behind an interface, which static methods cannot.
     */
    public class OrderProcessor
    {
        private readonly List<OrderLine> _lines = new();

        public string Customer { get; }
        public decimal DiscountRate { get; }
        public bool IsProcessed { get; private set; }
        public IReadOnlyList<OrderLine> Lines => _lines.AsReadOnly();

        public OrderProcessor(string customer, decimal discountRate = 0m)
        {
            if (discountRate is < 0 or > 1)
                throw new ArgumentOutOfRangeException(nameof(discountRate));
            Customer = customer;
            DiscountRate = discountRate;
        }

        public void AddLine(string product, decimal unitPrice, int quantity)
        {
            if (IsProcessed)
                throw new InvalidOperationException("Order already processed.");
            if (quantity <= 0)
                throw new ArgumentOutOfRangeException(nameof(quantity));
            _lines.Add(new OrderLine(product, unitPrice, quantity));
        }

        public decimal Subtotal => _lines.Sum(l => l.Total);
        public decimal Total => Math.Round(Subtotal * (1 - DiscountRate), 2);

        public string Process()
        {
            if (_lines.Count == 0)
                throw new InvalidOperationException("Cannot process an empty order.");
            IsProcessed = true;
            return $"{Customer}: {_lines.Count} line(s), total {Total:0.00}";
        }
    }

    public static class StaticVsInstanceDemo
    {
        public static void Run()
        {
            Console.WriteLine($"  5! = {MathHelper.Factorial(5)}, IsPrime(97) = {MathHelper.IsPrime(97)}, GCD(48, 18) = {MathHelper.GCD(48, 18)}");

            var asha = new OrderProcessor("Asha", 0.10m);
            asha.AddLine("Book", 400m, 2);
            var ravi = new OrderProcessor("Ravi");
            ravi.AddLine("Pen", 20m, 5);
            Console.WriteLine($"  {asha.Process()}");
            Console.WriteLine($"  {ravi.Process()}");
        }
    }
}

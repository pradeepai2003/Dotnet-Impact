using TplReflectionAttributes.Attributes;
using TplReflectionAttributes.Reflection;
using TplReflectionAttributes.Tpl;

namespace TplReflectionAttributes
{
    public class Program
    {
        public static void Main(string[] args)
        {
            Console.WriteLine("=== Task 3.10: Thread vs Task.Run vs Parallel.ForEach ===");
            // "--fast" runs a smaller benchmark so the demo finishes quickly (used by the tests).
            TplDemo.Run(args.Contains("--fast") ? new ParallelBenchmark(20, TimeSpan.FromMilliseconds(20)) : null);

            Console.WriteLine("\n=== Task 3.11: Reflection over Invoice ===");
            ReflectionDemo.Run();

            Console.WriteLine("\n=== Task 3.12: Custom [MaxLengthNo] attribute ===");
            AttributeDemo.Run();
        }
    }
}

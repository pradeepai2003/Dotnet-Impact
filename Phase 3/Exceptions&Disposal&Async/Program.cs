using ExceptionsDisposalAsync.Async;
using ExceptionsDisposalAsync.Disposal;
using ExceptionsDisposalAsync.Exceptions;

namespace ExceptionsDisposalAsync
{
    public class Program
    {
        public static async Task Main(string[] args)
        {
            Console.WriteLine("=== Task 3.1: Custom exceptions & catch order ===");
            ExceptionDemo.Run();

            Console.WriteLine("\n=== Task 3.2: IDisposable / using / finalizer ===");
            DisposalDemo.Run();

            Console.WriteLine("\n=== Task 3.3: async/await & Task.WhenAll ===");
            // "--fast" shrinks the 3 s delay so the demo can run quickly (used by the tests).
            TimeSpan? delay = args.Contains("--fast") ? TimeSpan.FromMilliseconds(100) : null;
            await AsyncDemo.RunAsync(delay);
        }
    }
}

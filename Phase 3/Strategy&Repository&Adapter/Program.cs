using StrategyRepositoryAdapter.Adapter;
using StrategyRepositoryAdapter.Facade;
using StrategyRepositoryAdapter.Repository;
using StrategyRepositoryAdapter.Strategy;

namespace StrategyRepositoryAdapter
{
    public class Program
    {
        public static void Main(string[] args)
        {
            Console.WriteLine("=== Task 3.7: Strategy (payments) ===");
            StrategyDemo.Run();

            Console.WriteLine("\n=== Task 3.8: Repository + Unit of Work ===");
            RepositoryDemo.Run();

            Console.WriteLine("\n=== Task 3.9: Adapter (JSON -> XML) ===");
            AdapterDemo.Run();

            Console.WriteLine("\n=== Task 3.9: Facade (PlaceOrder) ===");
            FacadeDemo.Run();

            Console.WriteLine("\n(Short notes on 8 more patterns: see PATTERN-NOTES.md)");
        }
    }
}

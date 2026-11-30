using InterfaceStaticSorting.InterfaceVsAbstract;
using InterfaceStaticSorting.Sorting;
using InterfaceStaticSorting.StaticVsInstance;

namespace InterfaceStaticSorting
{
    public class Program
    {
        public static void Main(string[] args)
        {
            Console.WriteLine("=== Task 3.13: Interface vs Abstract class ===");
            ComparisonDemo.Run();

            Console.WriteLine("\n=== Task 3.13: Static vs Instance ===");
            StaticVsInstanceDemo.Run();

            Console.WriteLine("\n=== Task 3.14: IComparable vs IComparer ===");
            EmployeeSortDemo.Run();
        }
    }
}

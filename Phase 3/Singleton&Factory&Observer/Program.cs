using SingletonFactoryObserver.Factory;
using SingletonFactoryObserver.Observer;
using SingletonFactoryObserver.Singleton;

namespace SingletonFactoryObserver
{
    public class Program
    {
        public static void Main(string[] args)
        {
            Console.WriteLine("=== Task 3.4: Thread-safe Singleton ===");
            SingletonDemo.Run();

            Console.WriteLine("\n=== Task 3.5: Simple Factory & Factory Method ===");
            FactoryDemo.Run();

            Console.WriteLine("\n=== Task 3.6: Observer (interface vs events) ===");
            ObserverDemo.Run();
        }
    }
}

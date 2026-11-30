// Task 3.4 - Thread-safe Singleton via Lazy<T> (plus the classic double-checked lock for comparison).
using System.Collections.Concurrent;

namespace SingletonFactoryObserver.Singleton
{
    /*
     * Lazy<T> with the default LazyThreadSafetyMode.ExecutionAndPublication guarantees the
     * factory runs EXACTLY once even if many threads hit .Value at the same moment.
     * 'sealed' + private ctor => nobody can subclass or 'new' a second instance.
     */
    public sealed class Logger
    {
        private static readonly Lazy<Logger> _instance = new(() => new Logger());
        private static int _instancesCreated;

        private readonly ConcurrentQueue<string> _messages = new();

        public static Logger Instance => _instance.Value;

        // Proof for tests/demos: must stay at 1 no matter how many threads ask.
        public static int InstancesCreated => _instancesCreated;

        private Logger() => Interlocked.Increment(ref _instancesCreated);

        public IReadOnlyCollection<string> Messages => _messages.ToArray();

        public void Log(string message) => _messages.Enqueue(message);

        public void Clear() => _messages.Clear();
    }

    // The same guarantee written by hand: double-checked locking.
    public sealed class LockLogger
    {
        private static readonly object _sync = new();
        private static volatile LockLogger? _instance;

        private LockLogger() { }

        public static LockLogger Instance
        {
            get
            {
                if (_instance == null)              // 1st check: skip the lock once created
                {
                    lock (_sync)
                    {
                        _instance ??= new LockLogger(); // 2nd check: only one thread creates it
                    }
                }
                return _instance;
            }
        }
    }

    public static class SingletonDemo
    {
        // Returns every hash code observed so callers can verify they are identical.
        public static IReadOnlyCollection<int> Run()
        {
            var hashes = new ConcurrentBag<int>();

            void Use(string who)
            {
                Logger logger = Logger.Instance;
                int hash = logger.GetHashCode();
                hashes.Add(hash);
                logger.Log($"{who} logged");
                Console.WriteLine($"  {who,-7} -> Logger hash {hash}");
            }

            Thread[] threads = Enumerable.Range(1, 5)
                .Select(i => new Thread(() => Use($"Thread{i}")))
                .ToArray();
            foreach (Thread t in threads) t.Start();
            foreach (Thread t in threads) t.Join();

            Task[] tasks = Enumerable.Range(1, 5)
                .Select(i => Task.Run(() => Use($"Task{i}")))
                .ToArray();
            Task.WaitAll(tasks);

            Console.WriteLine($"Distinct hash codes: {hashes.Distinct().Count()}, instances created: {Logger.InstancesCreated}");
            Console.WriteLine($"LockLogger same instance: {ReferenceEquals(LockLogger.Instance, LockLogger.Instance)}");
            return hashes;
        }
    }
}

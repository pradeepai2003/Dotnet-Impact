// Task 3.3 - async/await, Task.Delay, Task.WhenAll (concurrent vs sequential).
using System.Diagnostics;

namespace ExceptionsDisposalAsync.Async
{
    public record UserData(int Id, string Name);

    public record TimingResult(TimeSpan Sequential, TimeSpan Concurrent)
    {
        public double Speedup => Sequential.TotalMilliseconds / Math.Max(Concurrent.TotalMilliseconds, 1);
    }

    public class UserDataService
    {
        private static readonly string[] Names = { "Asha", "Ravi", "Meena", "Kiran", "Divya" };

        // The spec asks for 3 s; tests pass a smaller delay to stay fast.
        public TimeSpan Delay { get; }

        public UserDataService(TimeSpan? delay = null) => Delay = delay ?? TimeSpan.FromSeconds(3);

        public async Task<UserData> FetchUserDataAsync(int id)
        {
            Console.WriteLine($"  [{id}] before await (thread {Environment.CurrentManagedThreadId})");
            await Task.Delay(Delay);    // non-blocking: the thread is released while we wait
            Console.WriteLine($"  [{id}] after await  (thread {Environment.CurrentManagedThreadId})");
            return new UserData(id, Names[(id - 1) % Names.Length]);
        }

        // Each await finishes before the next fetch starts: total ~= 3 x Delay.
        public async Task<List<UserData>> FetchSequentialAsync(params int[] ids)
        {
            var results = new List<UserData>();
            foreach (int id in ids)
                results.Add(await FetchUserDataAsync(id));
            return results;
        }

        // All fetches start immediately and are awaited together: total ~= 1 x Delay.
        public async Task<List<UserData>> FetchConcurrentAsync(params int[] ids)
        {
            Task<UserData>[] tasks = ids.Select(FetchUserDataAsync).ToArray();
            UserData[] results = await Task.WhenAll(tasks);
            return results.ToList();
        }

        public async Task<TimingResult> CompareAsync(params int[] ids)
        {
            var sw = Stopwatch.StartNew();
            await FetchSequentialAsync(ids);
            TimeSpan sequential = sw.Elapsed;

            sw.Restart();
            await FetchConcurrentAsync(ids);
            TimeSpan concurrent = sw.Elapsed;

            return new TimingResult(sequential, concurrent);
        }
    }

    public static class AsyncDemo
    {
        public static async Task RunAsync(TimeSpan? delay = null)
        {
            var service = new UserDataService(delay);
            TimingResult timing = await service.CompareAsync(1, 2, 3);
            Console.WriteLine($"Sequential : {timing.Sequential.TotalMilliseconds:0} ms");
            Console.WriteLine($"WhenAll    : {timing.Concurrent.TotalMilliseconds:0} ms");
            Console.WriteLine($"Speedup    : {timing.Speedup:0.0}x");
        }
    }
}

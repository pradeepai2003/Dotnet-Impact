// Task 3.10 - Sequential foreach vs Thread vs Task.Run vs Parallel.ForEach.
using System.Collections.Concurrent;
using System.Diagnostics;

namespace TplReflectionAttributes.Tpl
{
    public record BenchmarkResult(string Approach, TimeSpan Elapsed, int Completed);

    /*
     * Each "operation" blocks for ~100 ms (Thread.Sleep simulates CPU/IO work that ties up a thread).
     *  - Sequential : 100 x 100 ms ~= 10 s, one thread.
     *  - Thread     : one OS thread per item - fast here, but threads are expensive (~1 MB stack each)
     *                 and nothing limits how many you create.
     *  - Task.Run   : work items queued on the ThreadPool; the pool grows gradually, so blocking
     *                 work ramps up slower than raw threads.
     *  - Parallel.ForEach : partitions the items across pool threads (~one per core by default);
     *                 the simplest correct choice for data-parallel loops.
     */
    public class ParallelBenchmark
    {
        public int Operations { get; }
        public TimeSpan WorkDuration { get; }

        public ParallelBenchmark(int operations = 100, TimeSpan? workDuration = null)
        {
            if (operations <= 0) throw new ArgumentOutOfRangeException(nameof(operations));
            Operations = operations;
            WorkDuration = workDuration ?? TimeSpan.FromMilliseconds(100);
        }

        private void SimulatedOperation(ConcurrentBag<int> done, int item)
        {
            Thread.Sleep(WorkDuration);
            done.Add(item);
        }

        private BenchmarkResult Measure(string approach, Action<ConcurrentBag<int>> body)
        {
            var done = new ConcurrentBag<int>();
            var sw = Stopwatch.StartNew();
            body(done);
            sw.Stop();
            return new BenchmarkResult(approach, sw.Elapsed, done.Count);
        }

        public BenchmarkResult RunSequential() => Measure("Sequential foreach", done =>
        {
            foreach (int i in Enumerable.Range(0, Operations))
                SimulatedOperation(done, i);
        });

        public BenchmarkResult RunThreads() => Measure("new Thread per item", done =>
        {
            Thread[] threads = Enumerable.Range(0, Operations)
                .Select(i => new Thread(() => SimulatedOperation(done, i)))
                .ToArray();
            foreach (Thread t in threads) t.Start();
            foreach (Thread t in threads) t.Join();
        });

        public BenchmarkResult RunTasks() => Measure("Task.Run + WaitAll", done =>
        {
            Task[] tasks = Enumerable.Range(0, Operations)
                .Select(i => Task.Run(() => SimulatedOperation(done, i)))
                .ToArray();
            Task.WaitAll(tasks);
        });

        public BenchmarkResult RunParallelForEach() => Measure("Parallel.ForEach", done =>
            Parallel.ForEach(Enumerable.Range(0, Operations), i => SimulatedOperation(done, i)));

        public IReadOnlyList<BenchmarkResult> RunAll() =>
            new[] { RunSequential(), RunThreads(), RunTasks(), RunParallelForEach() };
    }

    public static class TplDemo
    {
        public static void Run(ParallelBenchmark? benchmark = null)
        {
            benchmark ??= new ParallelBenchmark();
            Console.WriteLine($"{benchmark.Operations} operations x {benchmark.WorkDuration.TotalMilliseconds:0} ms on {Environment.ProcessorCount} cores");
            IReadOnlyList<BenchmarkResult> results = benchmark.RunAll();
            foreach (BenchmarkResult r in results)
                Console.WriteLine($"  {r.Approach,-20} {r.Elapsed.TotalMilliseconds,8:0} ms  ({r.Completed} done)");

            double speedup = results[0].Elapsed / results[3].Elapsed;
            Console.WriteLine($"Parallel.ForEach speedup over sequential: {speedup:0.0}x");
        }
    }
}

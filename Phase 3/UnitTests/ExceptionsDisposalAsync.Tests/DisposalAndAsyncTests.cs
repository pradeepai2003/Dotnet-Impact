using System.Reflection;
using ExceptionsDisposalAsync.Async;
using ExceptionsDisposalAsync.Disposal;

namespace ExceptionsDisposalAsync.Tests
{
    // Task 3.2 - IDisposable / using / finalizer
    public class TempFileManagerTests
    {
        [Fact]
        public void File_ExistsInsideUsing_AndIsGoneAfter()
        {
            string path;
            using (var temp = new TempFileManager())
            {
                path = temp.FilePath;
                Assert.True(File.Exists(path));
            }
            Assert.False(File.Exists(path));
        }

        [Fact]
        public void Constructor_WithContent_WritesIt_AndWriteAppends()
        {
            using var temp = new TempFileManager("abc");
            temp.Write("def");
            Assert.Equal("abcdef", temp.Read());
        }

        [Fact]
        public void Dispose_IsIdempotent_AndBlocksFurtherUse()
        {
            var temp = new TempFileManager("x");
            temp.Dispose();
            temp.Dispose();   // second call must not throw

            Assert.True(temp.IsDisposed);
            Assert.Throws<ObjectDisposedException>(() => temp.Read());
            Assert.Throws<ObjectDisposedException>(() => temp.Write("y"));
        }

        [Fact]
        public void Dispose_WhenFileAlreadyDeleted_DoesNotThrow()
        {
            var temp = new TempFileManager();
            File.Delete(temp.FilePath);
            temp.Dispose();
            Assert.True(temp.IsDisposed);
        }

        [Fact]
        public void Finalizer_DeletesFile_WhenDisposeWasForgotten()
        {
            var temp = new TempFileManager();
            string path = temp.FilePath;

            // Invoke the finalizer directly (deterministic, unlike waiting for the GC).
            MethodInfo finalizer = typeof(TempFileManager)
                .GetMethod("Finalize", BindingFlags.Instance | BindingFlags.NonPublic)!;
            finalizer.Invoke(temp, null);
            GC.SuppressFinalize(temp);

            Assert.False(File.Exists(path));
            Assert.True(temp.IsDisposed);
        }

        [Fact]
        public void DisposalDemo_Run_ShowsFileLifecycle()
        {
            string output = ConsoleCapture.Run(DisposalDemo.Run);

            Assert.Contains("Inside using : exists = True, content = 'hello world'", output);
            Assert.Contains("After using  : exists = False", output);
            Assert.Contains("using declaration file exists: True", output);
        }
    }

    // Task 3.3 - async/await + Task.WhenAll
    public class UserDataServiceTests
    {
        private static readonly TimeSpan ShortDelay = TimeSpan.FromMilliseconds(200);

        [Fact]
        public void DefaultDelay_IsThreeSeconds()
        {
            Assert.Equal(TimeSpan.FromSeconds(3), new UserDataService().Delay);
        }

        [Fact]
        public void FetchUserDataAsync_PrintsBeforeAndAfterAwait()
        {
            var service = new UserDataService(TimeSpan.FromMilliseconds(10));
            UserData? user = null;

            string output = ConsoleCapture.Run(() => user = service.FetchUserDataAsync(2).GetAwaiter().GetResult());

            Assert.Equal(new UserData(2, "Ravi"), user);
            string[] lines = ConsoleCapture.Lines(output);
            Assert.StartsWith("  [2] before await", lines[0]);
            Assert.StartsWith("  [2] after await", lines[1]);
        }

        [Fact]
        public void FetchSequentialAndConcurrent_ReturnSameUsersInOrder()
        {
            var service = new UserDataService(TimeSpan.FromMilliseconds(10));
            List<UserData>? seq = null, conc = null;

            ConsoleCapture.Run(() =>
            {
                seq = service.FetchSequentialAsync(1, 2, 3, 6).GetAwaiter().GetResult();
                conc = service.FetchConcurrentAsync(1, 2, 3, 6).GetAwaiter().GetResult();
            });

            Assert.Equal(seq, conc);
            Assert.Equal(new[] { "Asha", "Ravi", "Meena", "Asha" }, seq!.Select(u => u.Name));
        }

        [Fact]
        public void WhenAll_IsMeasurablyFasterThanSequential()
        {
            var service = new UserDataService(ShortDelay);
            TimingResult? timing = null;

            ConsoleCapture.Run(() => timing = service.CompareAsync(1, 2, 3).GetAwaiter().GetResult());

            // Sequential ~= 3 x delay, concurrent ~= 1 x delay.
            Assert.True(timing!.Sequential >= ShortDelay * 3);
            Assert.True(timing.Concurrent < ShortDelay * 2.5);
            Assert.True(timing.Speedup > 1.5, $"Speedup was only {timing.Speedup:0.00}x");
        }

        [Fact]
        public void TimingResult_Speedup_GuardsAgainstZero()
        {
            var timing = new TimingResult(TimeSpan.FromMilliseconds(300), TimeSpan.Zero);
            Assert.Equal(300, timing.Speedup);
        }

        [Fact]
        public void AsyncDemo_RunAsync_PrintsTimings()
        {
            string output = ConsoleCapture.Run(() =>
                AsyncDemo.RunAsync(TimeSpan.FromMilliseconds(20)).GetAwaiter().GetResult());

            Assert.Contains("Sequential :", output);
            Assert.Contains("WhenAll    :", output);
            Assert.Contains("Speedup    :", output);
        }
    }

    public class ProgramTests
    {
        [Fact]
        public void Main_Fast_RunsAllThreeTasks()
        {
            string output = ConsoleCapture.Run(() =>
                Program.Main(new[] { "--fast" }).GetAwaiter().GetResult());

            Assert.Contains("=== Task 3.1", output);
            Assert.Contains("=== Task 3.2", output);
            Assert.Contains("=== Task 3.3", output);
            Assert.Contains("Speedup", output);
        }
    }
}

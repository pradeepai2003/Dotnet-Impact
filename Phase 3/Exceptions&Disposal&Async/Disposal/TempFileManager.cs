// Task 3.2 - IDisposable, using, finalizer + GC.SuppressFinalize (the Dispose pattern).
namespace ExceptionsDisposalAsync.Disposal
{
    /*
     * WHY BOTH a finalizer AND Dispose()?
     *  - Dispose() is the DETERMINISTIC path: 'using' calls it the moment the block ends,
     *    so the temp file is deleted right away.
     *  - The finalizer (~TempFileManager) is a SAFETY NET: if someone forgets 'using'/Dispose,
     *    the GC will eventually run it and the file still gets cleaned up (just later).
     *  - GC.SuppressFinalize(this) in Dispose() tells the GC "already cleaned up, skip the
     *    finalizer". Objects with pending finalizers survive an extra GC cycle and go through
     *    the finalizer queue, so suppressing it makes disposed objects cheaper to collect.
     */
    public class TempFileManager : IDisposable
    {
        private bool _disposed;

        public string FilePath { get; }
        public bool IsDisposed => _disposed;

        public TempFileManager(string? content = null)
        {
            FilePath = Path.GetTempFileName();           // creates an empty file on disk
            if (content != null)
                File.WriteAllText(FilePath, content);
        }

        public void Write(string text)
        {
            ObjectDisposedException.ThrowIf(_disposed, this);
            File.AppendAllText(FilePath, text);
        }

        public string Read()
        {
            ObjectDisposedException.ThrowIf(_disposed, this);
            return File.ReadAllText(FilePath);
        }

        public void Dispose()
        {
            Dispose(disposing: true);
            GC.SuppressFinalize(this);   // finalizer no longer needed
        }

        // disposing = true  -> called from Dispose(): safe to touch other managed objects.
        // disposing = false -> called from the finalizer: only release unmanaged state.
        protected virtual void Dispose(bool disposing)
        {
            if (_disposed)
                return;                  // Dispose must be safe to call more than once

            if (File.Exists(FilePath))
                File.Delete(FilePath);

            _disposed = true;
        }

        ~TempFileManager()
        {
            Dispose(disposing: false);
        }
    }

    public static class DisposalDemo
    {
        public static void Run()
        {
            string path;
            using (var temp = new TempFileManager("hello"))
            {
                path = temp.FilePath;
                temp.Write(" world");
                Console.WriteLine($"Inside using : exists = {File.Exists(path)}, content = '{temp.Read()}'");
            }   // <- Dispose() runs here
            Console.WriteLine($"After using  : exists = {File.Exists(path)}");

            // C# 8 'using declaration': disposed at the end of the enclosing scope.
            using var another = new TempFileManager();
            Console.WriteLine($"using declaration file exists: {File.Exists(another.FilePath)}");
        }
    }
}

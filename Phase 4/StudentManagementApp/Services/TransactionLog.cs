// Task 4.9 - Transaction log: every add/update/delete appended to a private, append-only history.
namespace StudentManagementApp.Services
{
    public record TransactionEntry(int Sequence, DateTimeOffset Timestamp, string Action,
                                   string EntityType, int EntityId, string Details);

    public interface ITransactionLog
    {
        IReadOnlyList<TransactionEntry> Entries { get; }
        void Record(string action, string entityType, int entityId, string details);
    }

    // Encapsulation (Phase 2 idea): the list is private; outsiders can append through Record()
    // and read a read-only view, but can never edit or remove past entries.
    public class TransactionLog : ITransactionLog
    {
        private readonly List<TransactionEntry> _entries = new();
        private readonly TimeProvider _time;

        public TransactionLog(TimeProvider time) => _time = time ?? throw new ArgumentNullException(nameof(time));

        public IReadOnlyList<TransactionEntry> Entries => _entries.AsReadOnly();

        public void Record(string action, string entityType, int entityId, string details) =>
            _entries.Add(new TransactionEntry(_entries.Count + 1, _time.GetLocalNow(), action, entityType, entityId, details));
    }
}

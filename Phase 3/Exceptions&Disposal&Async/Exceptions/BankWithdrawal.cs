// Task 3.1 - Custom exception + try/catch/finally in a withdrawal scenario.
namespace ExceptionsDisposalAsync.Exceptions
{
    /*
     * Custom exception conventions:
     *  - Name ends with "Exception" and derives from Exception (not ApplicationException).
     *  - Carries extra data (DeficitAmount) so callers can react without parsing the message.
     *  - Offers the standard constructors (message / message + inner).
     */
    public class InsufficientFundsException : Exception
    {
        public decimal DeficitAmount { get; }

        public InsufficientFundsException(decimal deficitAmount)
            : this(deficitAmount, $"Insufficient funds: short by {deficitAmount:0.00}.")
        {
        }

        public InsufficientFundsException(decimal deficitAmount, string message)
            : base(message) => DeficitAmount = deficitAmount;

        public InsufficientFundsException(decimal deficitAmount, string message, Exception innerException)
            : base(message, innerException) => DeficitAmount = deficitAmount;
    }

    public class Account
    {
        private readonly List<string> _auditLog = new();

        public string Owner { get; }
        public decimal Balance { get; private set; }

        // Every attempt (success OR failure) is recorded here by the finally block.
        public IReadOnlyList<string> AuditLog => _auditLog.AsReadOnly();

        public Account(string owner, decimal openingBalance)
        {
            if (openingBalance < 0)
                throw new ArgumentOutOfRangeException(nameof(openingBalance), "Opening balance cannot be negative.");
            Owner = owner;
            Balance = openingBalance;
        }

        // Throws: the caller decides how to handle the failure.
        public void Withdraw(decimal amount)
        {
            if (amount <= 0)
                throw new ArgumentOutOfRangeException(nameof(amount), "Amount must be positive.");
            if (amount > Balance)
                throw new InsufficientFundsException(amount - Balance);
            Balance -= amount;
        }

        // try / catch / finally: returns true on success; finally ALWAYS logs the attempt.
        public bool TryWithdraw(decimal amount)
        {
            bool success = false;
            try
            {
                Withdraw(amount);
                success = true;
                Console.WriteLine($"Withdrew {amount:0.00}. New balance: {Balance:0.00}");
            }
            catch (InsufficientFundsException ex)
            {
                Console.WriteLine($"Declined: {ex.Message} (deficit {ex.DeficitAmount:0.00})");
            }
            catch (ArgumentOutOfRangeException ex)
            {
                Console.WriteLine($"Invalid amount: {ex.ParamName}");
            }
            finally
            {
                // Runs whether we returned normally or an exception was caught.
                string entry = $"Attempt to withdraw {amount:0.00} -> {(success ? "OK" : "FAILED")}";
                _auditLog.Add(entry);
                Console.WriteLine($"[finally] {entry}");
            }
            return success;
        }
    }

    public static class NumberParser
    {
        /*
         * Catch order: most specific -> most general.
         * If 'catch (Exception)' came first, every later catch would be unreachable:
         *
         *   catch (Exception) { ... }
         *   catch (FormatException) { ... }   // ERROR CS0160: A previous catch clause already
         *                                     // catches all exceptions of this or of a super
         *                                     // type ('Exception')
         *
         * The compiler rejects it because FormatException IS-A Exception, so the first
         * handler would always win and the second could never run (dead code).
         */
        public static string ParseAndDescribe(string? input)
        {
            try
            {
                int value = int.Parse(input!);
                return $"Parsed {value}";
            }
            catch (FormatException)
            {
                return $"FormatException: '{input}' is not a whole number";
            }
            catch (OverflowException)
            {
                return $"OverflowException: '{input}' is outside the Int32 range";
            }
            catch (Exception ex)
            {
                // Anything else (here: ArgumentNullException for a null input).
                return $"{ex.GetType().Name}: unexpected error";
            }
        }
    }

    public static class ExceptionDemo
    {
        public static void Run()
        {
            var account = new Account("Pradeep", 500m);
            account.TryWithdraw(200m);
            account.TryWithdraw(1000m);
            account.TryWithdraw(-5m);

            try
            {
                account.Withdraw(999m);
            }
            catch (InsufficientFundsException ex)
            {
                Console.WriteLine($"Caller caught it directly: deficit = {ex.DeficitAmount:0.00}");
            }

            Console.WriteLine();
            foreach (string? input in new[] { "42", "abc", "99999999999", null })
                Console.WriteLine($"  {input ?? "null",-12} -> {NumberParser.ParseAndDescribe(input)}");
        }
    }
}

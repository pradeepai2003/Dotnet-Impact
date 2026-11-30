using ExceptionsDisposalAsync.Exceptions;

namespace ExceptionsDisposalAsync.Tests
{
    // Task 3.1 - custom exception, try/catch/finally, catch ordering
    public class ExceptionTests
    {
        [Fact]
        public void InsufficientFundsException_CarriesDeficitAndMessage()
        {
            var ex = ConsoleCapture.WithCulture(() => new InsufficientFundsException(150.5m));

            Assert.Equal(150.5m, ex.DeficitAmount);
            Assert.Equal("Insufficient funds: short by 150.50.", ex.Message);
            Assert.IsAssignableFrom<Exception>(ex);
        }

        [Fact]
        public void InsufficientFundsException_WithInnerException_KeepsBoth()
        {
            var inner = new InvalidOperationException("db down");
            var ex = new InsufficientFundsException(10m, "custom", inner);

            Assert.Equal(10m, ex.DeficitAmount);
            Assert.Equal("custom", ex.Message);
            Assert.Same(inner, ex.InnerException);
        }

        [Fact]
        public void Account_NegativeOpeningBalance_Throws()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new Account("X", -1m));
        }

        [Fact]
        public void Withdraw_WithinBalance_ReducesBalance()
        {
            var account = new Account("Asha", 500m);
            account.Withdraw(200m);
            Assert.Equal(300m, account.Balance);
        }

        [Fact]
        public void Withdraw_MoreThanBalance_ThrowsWithDeficit()
        {
            var account = new Account("Asha", 500m);

            var ex = Assert.Throws<InsufficientFundsException>(() => account.Withdraw(800m));

            Assert.Equal(300m, ex.DeficitAmount);
            Assert.Equal(500m, account.Balance);
        }

        [Theory]
        [InlineData(0)]
        [InlineData(-10)]
        public void Withdraw_NonPositiveAmount_Throws(decimal amount)
        {
            var account = new Account("Asha", 500m);
            var ex = Assert.Throws<ArgumentOutOfRangeException>(() => account.Withdraw(amount));
            Assert.Equal("amount", ex.ParamName);
        }

        [Fact]
        public void TryWithdraw_Success_LogsOkInFinally()
        {
            var account = new Account("Asha", 500m);

            string output = ConsoleCapture.Run(() => Assert.True(account.TryWithdraw(100m)));

            Assert.Equal(400m, account.Balance);
            Assert.Equal("Attempt to withdraw 100.00 -> OK", Assert.Single(account.AuditLog));
            Assert.Contains("Withdrew 100.00. New balance: 400.00", output);
            Assert.Contains("[finally] Attempt to withdraw 100.00 -> OK", output);
        }

        [Fact]
        public void TryWithdraw_InsufficientFunds_StillLogsInFinally()
        {
            var account = new Account("Asha", 500m);

            string output = ConsoleCapture.Run(() => Assert.False(account.TryWithdraw(700m)));

            Assert.Equal(500m, account.Balance);
            Assert.Equal("Attempt to withdraw 700.00 -> FAILED", Assert.Single(account.AuditLog));
            Assert.Contains("deficit 200.00", output);
        }

        [Fact]
        public void TryWithdraw_InvalidAmount_StillLogsInFinally()
        {
            var account = new Account("Asha", 500m);

            string output = ConsoleCapture.Run(() => Assert.False(account.TryWithdraw(-5m)));

            Assert.Contains("Invalid amount: amount", output);
            Assert.Single(account.AuditLog);
        }

        [Fact]
        public void TryWithdraw_EveryAttemptIsAudited()
        {
            var account = new Account("Asha", 500m);
            ConsoleCapture.Run(() =>
            {
                account.TryWithdraw(100m);
                account.TryWithdraw(1000m);
                account.TryWithdraw(0m);
            });
            Assert.Equal(3, account.AuditLog.Count);
        }

        [Theory]
        [InlineData("42", "Parsed 42")]
        [InlineData("-7", "Parsed -7")]
        [InlineData("abc", "FormatException: 'abc' is not a whole number")]
        [InlineData("", "FormatException: '' is not a whole number")]
        [InlineData("99999999999", "OverflowException: '99999999999' is outside the Int32 range")]
        [InlineData(null, "ArgumentNullException: unexpected error")]
        public void ParseAndDescribe_HitsTheRightCatchBlock(string? input, string expected)
        {
            Assert.Equal(expected, NumberParser.ParseAndDescribe(input));
        }

        [Fact]
        public void ExceptionDemo_Run_ShowsAllPaths()
        {
            string output = ConsoleCapture.Run(ExceptionDemo.Run);

            Assert.Contains("Withdrew 200.00", output);
            Assert.Contains("Declined:", output);
            Assert.Contains("Caller caught it directly: deficit = 699.00", output);
            Assert.Contains("OverflowException", output);
            Assert.Contains("ArgumentNullException", output);
        }
    }
}

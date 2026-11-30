using StrategyRepositoryAdapter.Strategy;

namespace StrategyRepositoryAdapter.Tests
{
    // Task 3.7 - Strategy
    public class StrategyTests
    {
        private static ShoppingCart CartWorth(decimal total)
        {
            var cart = new ShoppingCart();
            cart.AddItem("Item", total);
            return cart;
        }

        [Fact]
        public void CreditCard_AddsTwoPercentAndMasksCard()
        {
            var strategy = new CreditCardPayment("4111111111111234");

            PaymentResult result = ConsoleCapture.WithCulture(() => strategy.Pay(1000m));

            Assert.True(result.Success);
            Assert.Equal("CreditCard", result.Method);
            Assert.Equal(1020m, result.Amount);
            Assert.Equal("**** 1234", strategy.MaskedCard);
            Assert.Contains("**** 1234", result.Message);
        }

        [Theory]
        [InlineData("")]
        [InlineData("123")]
        [InlineData(null)]
        public void CreditCard_InvalidNumber_Throws(string? card)
        {
            Assert.Throws<ArgumentException>(() => new CreditCardPayment(card!));
        }

        [Fact]
        public void Upi_PaysExactAmount()
        {
            PaymentResult result = ConsoleCapture.WithCulture(() => new UpiPayment("asha@okbank").Pay(500m));

            Assert.True(result.Success);
            Assert.Equal(500m, result.Amount);
            Assert.Equal("Paid 500.00 via UPI asha@okbank", result.Message);
        }

        [Fact]
        public void Upi_AboveLimit_Fails()
        {
            PaymentResult result = new UpiPayment("asha@okbank").Pay(UpiPayment.Limit + 1);

            Assert.False(result.Success);
            Assert.Contains("limit", result.Message);
        }

        [Fact]
        public void Upi_AtLimit_Succeeds()
        {
            Assert.True(new UpiPayment("a@b").Pay(UpiPayment.Limit).Success);
        }

        [Theory]
        [InlineData("noatsign")]
        [InlineData(" ")]
        public void Upi_InvalidId_Throws(string id)
        {
            Assert.Throws<ArgumentException>(() => new UpiPayment(id));
        }

        [Fact]
        public void NetBanking_AddsFlatFee()
        {
            var strategy = new NetBankingPayment("HDFC");
            PaymentResult result = ConsoleCapture.WithCulture(() => strategy.Pay(200m));

            Assert.True(result.Success);
            Assert.Equal(210m, result.Amount);
            Assert.Equal("HDFC", strategy.Bank);
            Assert.Contains("HDFC net banking", result.Message);
        }

        [Fact]
        public void NetBanking_BlankBank_Throws()
        {
            Assert.Throws<ArgumentException>(() => new NetBankingPayment(""));
        }

        [Fact]
        public void Cart_SwappingStrategyAtRuntime_ChangesBehaviour()
        {
            ShoppingCart cart = CartWorth(1000m);

            cart.SetPaymentStrategy(new CreditCardPayment("1111222233334444"));
            PaymentResult card = cart.Checkout();
            cart.SetPaymentStrategy(new UpiPayment("x@y"));
            PaymentResult upi = cart.Checkout();
            cart.SetPaymentStrategy(new NetBankingPayment("SBI"));
            PaymentResult net = cart.Checkout();

            Assert.Equal((1020m, "CreditCard"), (card.Amount, card.Method));
            Assert.Equal((1000m, "UPI"), (upi.Amount, upi.Method));
            Assert.Equal((1010m, "NetBanking"), (net.Amount, net.Method));
            Assert.Equal("NetBanking", cart.CurrentStrategy);
        }

        [Fact]
        public void Cart_AcceptsAnyNewStrategy_WithoutChanges()
        {
            ShoppingCart cart = CartWorth(50m);
            cart.SetPaymentStrategy(new FreeVoucher());

            PaymentResult result = cart.Checkout();

            Assert.Equal(0m, result.Amount);
            Assert.Equal("Voucher", cart.CurrentStrategy);
        }

        private sealed class FreeVoucher : IPaymentStrategy
        {
            public string Name => "Voucher";
            public PaymentResult Pay(decimal amount) => new(true, Name, 0m, "Covered by voucher");
        }

        [Fact]
        public void Cart_TotalsLines()
        {
            var cart = new ShoppingCart();
            cart.AddItem("Keyboard", 1500m);
            cart.AddItem("Mouse", 500m, 2);

            Assert.Equal(2500m, cart.Total);
            Assert.Equal(2, cart.Items.Count);
            Assert.Equal(1000m, cart.Items[1].LineTotal);
        }

        [Fact]
        public void Cart_InvalidItems_Throw()
        {
            var cart = new ShoppingCart();
            Assert.Throws<ArgumentOutOfRangeException>(() => cart.AddItem("x", -1m));
            Assert.Throws<ArgumentOutOfRangeException>(() => cart.AddItem("x", 1m, 0));
        }

        [Fact]
        public void Checkout_WithoutStrategy_Throws()
        {
            ShoppingCart cart = CartWorth(10m);
            Assert.Null(cart.CurrentStrategy);
            Assert.Throws<InvalidOperationException>(() => cart.Checkout());
        }

        [Fact]
        public void Checkout_EmptyCart_Throws()
        {
            var cart = new ShoppingCart();
            cart.SetPaymentStrategy(new UpiPayment("a@b"));
            Assert.Throws<InvalidOperationException>(() => cart.Checkout());
        }

        [Fact]
        public void SetPaymentStrategy_Null_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => new ShoppingCart().SetPaymentStrategy(null!));
        }

        [Fact]
        public void StrategyDemo_Run_UsesAllThreeStrategies()
        {
            string output = ConsoleCapture.Run(StrategyDemo.Run);

            Assert.Contains("Cart total: 2500.00", output);
            Assert.Contains("CreditCard -> Charged 2550.00", output);
            Assert.Contains("UPI        -> Paid 2500.00", output);
            Assert.Contains("NetBanking -> Paid 2510.00", output);
        }
    }
}

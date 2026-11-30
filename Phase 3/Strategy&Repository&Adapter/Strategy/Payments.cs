// Task 3.7 - Strategy pattern: swap the payment algorithm at runtime.
namespace StrategyRepositoryAdapter.Strategy
{
    public record PaymentResult(bool Success, string Method, decimal Amount, string Message);

    // The STRATEGY contract: every payment method is interchangeable behind it.
    public interface IPaymentStrategy
    {
        string Name { get; }
        PaymentResult Pay(decimal amount);
    }

    public class CreditCardPayment : IPaymentStrategy
    {
        public const decimal SurchargeRate = 0.02m;   // 2% card fee
        private readonly string _cardNumber;

        public CreditCardPayment(string cardNumber)
        {
            if (string.IsNullOrWhiteSpace(cardNumber) || cardNumber.Length < 4)
                throw new ArgumentException("Card number must have at least 4 digits.", nameof(cardNumber));
            _cardNumber = cardNumber;
        }

        public string Name => "CreditCard";
        public string MaskedCard => $"**** {_cardNumber[^4..]}";

        public PaymentResult Pay(decimal amount)
        {
            decimal total = Math.Round(amount * (1 + SurchargeRate), 2);
            return new PaymentResult(true, Name, total, $"Charged {total:0.00} (incl. 2% fee) to card {MaskedCard}");
        }
    }

    public class UpiPayment : IPaymentStrategy
    {
        public const decimal Limit = 100_000m;   // per-transaction UPI cap
        public string UpiId { get; }

        public UpiPayment(string upiId)
        {
            if (string.IsNullOrWhiteSpace(upiId) || !upiId.Contains('@'))
                throw new ArgumentException("UPI id must look like name@bank.", nameof(upiId));
            UpiId = upiId;
        }

        public string Name => "UPI";

        public PaymentResult Pay(decimal amount) =>
            amount > Limit
                ? new PaymentResult(false, Name, amount, $"UPI limit of {Limit:0} exceeded")
                : new PaymentResult(true, Name, amount, $"Paid {amount:0.00} via UPI {UpiId}");
    }

    public class NetBankingPayment : IPaymentStrategy
    {
        public const decimal FlatFee = 10m;
        public string Bank { get; }

        public NetBankingPayment(string bank)
        {
            if (string.IsNullOrWhiteSpace(bank))
                throw new ArgumentException("Bank is required.", nameof(bank));
            Bank = bank;
        }

        public string Name => "NetBanking";

        public PaymentResult Pay(decimal amount)
        {
            decimal total = amount + FlatFee;
            return new PaymentResult(true, Name, total, $"Paid {total:0.00} (incl. {FlatFee:0} fee) via {Bank} net banking");
        }
    }

    public record CartItem(string Name, decimal Price, int Quantity)
    {
        public decimal LineTotal => Price * Quantity;
    }

    /*
     * The CONTEXT. ShoppingCart only knows IPaymentStrategy, so adding e.g. a WalletPayment
     * needs zero changes here (Open/Closed), and the strategy can change while the program runs.
     */
    public class ShoppingCart
    {
        private readonly List<CartItem> _items = new();
        private IPaymentStrategy? _paymentStrategy;

        public IReadOnlyList<CartItem> Items => _items.AsReadOnly();
        public decimal Total => _items.Sum(i => i.LineTotal);
        public string? CurrentStrategy => _paymentStrategy?.Name;

        public void AddItem(string name, decimal price, int quantity = 1)
        {
            if (price < 0) throw new ArgumentOutOfRangeException(nameof(price));
            if (quantity <= 0) throw new ArgumentOutOfRangeException(nameof(quantity));
            _items.Add(new CartItem(name, price, quantity));
        }

        public void SetPaymentStrategy(IPaymentStrategy strategy) =>
            _paymentStrategy = strategy ?? throw new ArgumentNullException(nameof(strategy));

        public PaymentResult Checkout()
        {
            if (_paymentStrategy is null)
                throw new InvalidOperationException("Select a payment method before checkout.");
            if (_items.Count == 0)
                throw new InvalidOperationException("Cart is empty.");
            return _paymentStrategy.Pay(Total);
        }
    }

    public static class StrategyDemo
    {
        public static void Run()
        {
            var cart = new ShoppingCart();
            cart.AddItem("Keyboard", 1500m);
            cart.AddItem("Mouse", 500m, 2);
            Console.WriteLine($"Cart total: {cart.Total:0.00}");

            IPaymentStrategy[] strategies =
            {
                new CreditCardPayment("4111111111111111"),
                new UpiPayment("pradeep@okbank"),
                new NetBankingPayment("HDFC")
            };

            // Same cart, same Checkout() call - only the plugged-in strategy changes.
            foreach (IPaymentStrategy strategy in strategies)
            {
                cart.SetPaymentStrategy(strategy);
                Console.WriteLine($"  {strategy.Name,-10} -> {cart.Checkout().Message}");
            }
        }
    }
}

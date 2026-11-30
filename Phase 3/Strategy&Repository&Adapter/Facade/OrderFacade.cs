// Task 3.9b - Facade: one PlaceOrder() call coordinates three subsystems.
namespace StrategyRepositoryAdapter.Facade
{
    public class InventoryService
    {
        private readonly Dictionary<string, int> _stock = new(StringComparer.OrdinalIgnoreCase);

        public InventoryService(IDictionary<string, int>? initialStock = null)
        {
            foreach (var (product, qty) in initialStock ?? new Dictionary<string, int>())
                _stock[product] = qty;
        }

        public int GetStock(string product) => _stock.TryGetValue(product, out int qty) ? qty : 0;

        public bool IsAvailable(string product, int quantity) => GetStock(product) >= quantity;

        public void Reserve(string product, int quantity)
        {
            if (!IsAvailable(product, quantity))
                throw new InvalidOperationException($"Not enough stock for {product}.");
            _stock[product] -= quantity;
        }

        public void Release(string product, int quantity) => _stock[product] = GetStock(product) + quantity;
    }

    public class PaymentService
    {
        public decimal Balance { get; private set; }

        public PaymentService(decimal balance) => Balance = balance;

        public bool Charge(decimal amount)
        {
            if (amount > Balance)
                return false;
            Balance -= amount;
            return true;
        }
    }

    public class ShippingService
    {
        private int _nextTracking = 1000;
        public List<string> Shipments { get; } = new();

        public string Ship(string product, int quantity, string address)
        {
            string tracking = $"TRK{_nextTracking++}";
            Shipments.Add($"{tracking}: {quantity} x {product} -> {address}");
            return tracking;
        }
    }

    public record OrderResult(bool Success, string Message, string? TrackingNumber = null);

    /*
     * FACADE: the client calls ONE method and never touches the three services directly.
     * The facade owns the ordering (reserve -> pay -> ship) and the compensation
     * (release stock if payment fails).
     */
    public class OrderFacade
    {
        private readonly InventoryService _inventory;
        private readonly PaymentService _payment;
        private readonly ShippingService _shipping;

        public OrderFacade(InventoryService inventory, PaymentService payment, ShippingService shipping)
        {
            _inventory = inventory ?? throw new ArgumentNullException(nameof(inventory));
            _payment = payment ?? throw new ArgumentNullException(nameof(payment));
            _shipping = shipping ?? throw new ArgumentNullException(nameof(shipping));
        }

        public OrderResult PlaceOrder(string product, int quantity, decimal unitPrice, string address)
        {
            if (quantity <= 0)
                return new OrderResult(false, "Quantity must be positive.");

            if (!_inventory.IsAvailable(product, quantity))
                return new OrderResult(false, $"Out of stock: {product}");
            _inventory.Reserve(product, quantity);

            decimal total = unitPrice * quantity;
            if (!_payment.Charge(total))
            {
                _inventory.Release(product, quantity);   // undo the reservation
                return new OrderResult(false, $"Payment of {total:0.00} declined");
            }

            string tracking = _shipping.Ship(product, quantity, address);
            return new OrderResult(true, $"Order placed: {quantity} x {product} for {total:0.00}", tracking);
        }
    }

    public static class FacadeDemo
    {
        public static void Run()
        {
            var inventory = new InventoryService(new Dictionary<string, int> { ["Laptop"] = 2, ["Phone"] = 5 });
            var facade = new OrderFacade(inventory, new PaymentService(100_000m), new ShippingService());

            Print(facade.PlaceOrder("Laptop", 1, 60_000m, "Chennai"));
            Print(facade.PlaceOrder("Laptop", 5, 60_000m, "Chennai"));
            Print(facade.PlaceOrder("Phone", 2, 30_000m, "Pune"));
            Console.WriteLine($"  Laptop stock left: {inventory.GetStock("Laptop")}, Phone stock left: {inventory.GetStock("Phone")}");

            static void Print(OrderResult r) =>
                Console.WriteLine($"  {(r.Success ? "OK  " : "FAIL")} {r.Message}{(r.TrackingNumber is null ? "" : $" [{r.TrackingNumber}]")}");
        }
    }
}

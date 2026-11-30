// Task 3.6 - Observer pattern, twice: a hand-rolled observer interface vs C# events.
namespace SingletonFactoryObserver.Observer
{
    /*
     * COMPARISON
     * ---------------------------------------------------------------------------------
     *                    | Custom IStockObserver              | C# event
     * -------------------+------------------------------------+------------------------
     *  Subscription      | Attach/Detach methods we write     | += / -= built into the language
     *  Storage           | our own List<IStockObserver>       | compiler-generated multicast delegate
     *  Subscriber needs  | to implement an interface          | any method with a matching signature
     *                    | (one class = one Update method)    | (lambdas, several handlers per class)
     *  Who can notify    | whatever we expose                 | only the declaring class can raise it
     *  Extra control     | easy to add priorities, filtering, | less control, but zero boilerplate
     *                    | async, return values               |
     * ---------------------------------------------------------------------------------
     * Rule of thumb: in .NET use events for in-process notifications; reach for an explicit
     * observer interface when observers need richer contracts (several callbacks, completion,
     * errors - see IObservable<T>/IObserver<T>) or when the subject must manage them itself.
     */

    // ---------- Version 1: custom observer interface ----------
    public interface IStockObserver
    {
        void Update(string symbol, decimal price);
    }

    public class StockTicker
    {
        private readonly List<IStockObserver> _observers = new();

        public string Symbol { get; }
        public decimal Price { get; private set; }
        public int ObserverCount => _observers.Count;

        public StockTicker(string symbol, decimal price)
        {
            Symbol = symbol;
            Price = price;
        }

        public void Attach(IStockObserver observer)
        {
            ArgumentNullException.ThrowIfNull(observer);
            if (!_observers.Contains(observer))
                _observers.Add(observer);
        }

        public bool Detach(IStockObserver observer) => _observers.Remove(observer);

        public void SetPrice(decimal newPrice)
        {
            if (newPrice == Price)
                return;                         // only notify on an actual change
            Price = newPrice;
            foreach (IStockObserver observer in _observers.ToList())
                observer.Update(Symbol, newPrice);
        }
    }

    public class Investor : IStockObserver
    {
        public string Name { get; }
        public List<decimal> ReceivedPrices { get; } = new();

        public Investor(string name) => Name = name;

        public void Update(string symbol, decimal price)
        {
            ReceivedPrices.Add(price);
            Console.WriteLine($"  [observer] {Name} notified: {symbol} = {price:0.00}");
        }
    }

    // ---------- Version 2: C# events ----------
    public class PriceChangedEventArgs : EventArgs
    {
        public string Symbol { get; }
        public decimal OldPrice { get; }
        public decimal NewPrice { get; }

        public PriceChangedEventArgs(string symbol, decimal oldPrice, decimal newPrice)
        {
            Symbol = symbol;
            OldPrice = oldPrice;
            NewPrice = newPrice;
        }
    }

    public class EventStockTicker
    {
        public event EventHandler<PriceChangedEventArgs>? PriceChanged;

        public string Symbol { get; }
        public decimal Price { get; private set; }
        public int SubscriberCount => PriceChanged?.GetInvocationList().Length ?? 0;

        public EventStockTicker(string symbol, decimal price)
        {
            Symbol = symbol;
            Price = price;
        }

        public void SetPrice(decimal newPrice)
        {
            if (newPrice == Price)
                return;
            decimal old = Price;
            Price = newPrice;
            PriceChanged?.Invoke(this, new PriceChangedEventArgs(Symbol, old, newPrice));
        }
    }

    public class EventInvestor
    {
        public string Name { get; }
        public List<decimal> ReceivedPrices { get; } = new();

        public EventInvestor(string name) => Name = name;

        public void OnPriceChanged(object? sender, PriceChangedEventArgs e)
        {
            ReceivedPrices.Add(e.NewPrice);
            Console.WriteLine($"  [event]    {Name} notified: {e.Symbol} {e.OldPrice:0.00} -> {e.NewPrice:0.00}");
        }
    }

    public static class ObserverDemo
    {
        public static void Run()
        {
            var ticker = new StockTicker("NAVX", 100m);
            var asha = new Investor("Asha");
            var ravi = new Investor("Ravi");
            ticker.Attach(asha);
            ticker.Attach(ravi);
            ticker.SetPrice(105.5m);
            ticker.Detach(ravi);
            ticker.SetPrice(99m);

            var eventTicker = new EventStockTicker("NAVX", 100m);
            var meena = new EventInvestor("Meena");
            var kiran = new EventInvestor("Kiran");
            eventTicker.PriceChanged += meena.OnPriceChanged;
            eventTicker.PriceChanged += kiran.OnPriceChanged;
            eventTicker.SetPrice(110m);
        }
    }
}

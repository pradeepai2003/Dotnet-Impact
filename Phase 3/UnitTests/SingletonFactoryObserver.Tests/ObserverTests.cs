using SingletonFactoryObserver.Observer;

namespace SingletonFactoryObserver.Tests
{
    // Task 3.6 - Observer (custom interface + C# events)
    public class ObserverTests
    {
        [Fact]
        public void SetPrice_NotifiesAllAttachedInvestors()
        {
            var ticker = new StockTicker("NAVX", 100m);
            var asha = new Investor("Asha");
            var ravi = new Investor("Ravi");
            ticker.Attach(asha);
            ticker.Attach(ravi);

            string output = ConsoleCapture.Run(() => ticker.SetPrice(120m));

            Assert.Equal(120m, ticker.Price);
            Assert.Equal(new[] { 120m }, asha.ReceivedPrices);
            Assert.Equal(new[] { 120m }, ravi.ReceivedPrices);
            Assert.Contains("Asha notified: NAVX = 120.00", output);
        }

        [Fact]
        public void SetPrice_SamePrice_DoesNotNotify()
        {
            var ticker = new StockTicker("NAVX", 100m);
            var asha = new Investor("Asha");
            ticker.Attach(asha);

            ticker.SetPrice(100m);

            Assert.Empty(asha.ReceivedPrices);
        }

        [Fact]
        public void Attach_IsIdempotent_AndRejectsNull()
        {
            var ticker = new StockTicker("NAVX", 100m);
            var asha = new Investor("Asha");
            ticker.Attach(asha);
            ticker.Attach(asha);

            Assert.Equal(1, ticker.ObserverCount);
            Assert.Throws<ArgumentNullException>(() => ticker.Attach(null!));
        }

        [Fact]
        public void Detach_StopsNotifications()
        {
            var ticker = new StockTicker("NAVX", 100m);
            var asha = new Investor("Asha");
            var ravi = new Investor("Ravi");
            ticker.Attach(asha);
            ticker.Attach(ravi);

            Assert.True(ticker.Detach(ravi));
            Assert.False(ticker.Detach(ravi));
            ConsoleCapture.Run(() => ticker.SetPrice(90m));

            Assert.Single(asha.ReceivedPrices);
            Assert.Empty(ravi.ReceivedPrices);
        }

        [Fact]
        public void Observer_CanDetachItselfDuringNotification()
        {
            var ticker = new StockTicker("NAVX", 100m);
            var selfRemoving = new SelfDetachingObserver(ticker);
            var asha = new Investor("Asha");
            ticker.Attach(selfRemoving);
            ticker.Attach(asha);

            ConsoleCapture.Run(() => ticker.SetPrice(101m));

            Assert.Equal(1, ticker.ObserverCount);
            Assert.Single(asha.ReceivedPrices);
        }

        private sealed class SelfDetachingObserver : IStockObserver
        {
            private readonly StockTicker _ticker;
            public SelfDetachingObserver(StockTicker ticker) => _ticker = ticker;
            public void Update(string symbol, decimal price) => _ticker.Detach(this);
        }

        [Fact]
        public void EventTicker_NotifiesAllSubscribersWithOldAndNewPrice()
        {
            var ticker = new EventStockTicker("NAVX", 100m);
            var meena = new EventInvestor("Meena");
            var kiran = new EventInvestor("Kiran");
            ticker.PriceChanged += meena.OnPriceChanged;
            ticker.PriceChanged += kiran.OnPriceChanged;
            PriceChangedEventArgs? args = null;
            object? sender = null;
            ticker.PriceChanged += (s, e) => { sender = s; args = e; };

            string output = ConsoleCapture.Run(() => ticker.SetPrice(110m));

            Assert.Equal(3, ticker.SubscriberCount);
            Assert.Equal(new[] { 110m }, meena.ReceivedPrices);
            Assert.Equal(new[] { 110m }, kiran.ReceivedPrices);
            Assert.Same(ticker, sender);
            Assert.Equal(("NAVX", 100m, 110m), (args!.Symbol, args.OldPrice, args.NewPrice));
            Assert.Contains("Kiran notified: NAVX 100.00 -> 110.00", output);
        }

        [Fact]
        public void EventTicker_NoSubscribers_OrSamePrice_IsSafe()
        {
            var ticker = new EventStockTicker("NAVX", 100m);
            ticker.SetPrice(100m);
            ticker.SetPrice(105m);

            Assert.Equal(0, ticker.SubscriberCount);
            Assert.Equal(105m, ticker.Price);
        }

        [Fact]
        public void EventTicker_Unsubscribe_StopsNotifications()
        {
            var ticker = new EventStockTicker("NAVX", 100m);
            var meena = new EventInvestor("Meena");
            ticker.PriceChanged += meena.OnPriceChanged;
            ticker.PriceChanged -= meena.OnPriceChanged;

            ticker.SetPrice(200m);

            Assert.Empty(meena.ReceivedPrices);
        }

        [Fact]
        public void ObserverDemo_Run_BothImplementationsNotify()
        {
            string output = ConsoleCapture.Run(ObserverDemo.Run);

            Assert.Contains("[observer] Ravi notified: NAVX = 105.50", output);
            Assert.DoesNotContain("Ravi notified: NAVX = 99.00", output);
            Assert.Contains("[event]    Meena notified", output);
            Assert.Contains("[event]    Kiran notified", output);
        }

        [Fact]
        public void Main_RunsAllThreeTasks()
        {
            string output = ConsoleCapture.Run(() => Program.Main(Array.Empty<string>()));

            Assert.Contains("=== Task 3.4", output);
            Assert.Contains("=== Task 3.5", output);
            Assert.Contains("=== Task 3.6", output);
        }
    }
}

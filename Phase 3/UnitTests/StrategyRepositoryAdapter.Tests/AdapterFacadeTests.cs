using System.Text.Json;
using System.Xml.Linq;
using StrategyRepositoryAdapter.Adapter;
using StrategyRepositoryAdapter.Facade;

namespace StrategyRepositoryAdapter.Tests
{
    // Task 3.9a - Adapter
    public class AdapterTests
    {
        [Fact]
        public void ConvertJsonToXml_MapsObjectsArraysAndScalars()
        {
            XDocument xml = XmlReportAdapter.ConvertJsonToXml(
                """{"id": 7, "name": "Asha", "paid": false, "note": null, "tags": ["a", "b"], "address": {"city": "Pune"}}""");

            XElement root = xml.Root!;
            Assert.Equal("Report", root.Name.LocalName);
            Assert.Equal("7", root.Element("id")!.Value);
            Assert.Equal("Asha", root.Element("name")!.Value);
            Assert.Equal("false", root.Element("paid")!.Value);
            Assert.Equal("", root.Element("note")!.Value);
            Assert.Equal(new[] { "a", "b" }, root.Element("tags")!.Elements("Item").Select(e => e.Value));
            Assert.Equal("Pune", root.Element("address")!.Element("city")!.Value);
        }

        [Fact]
        public void ConvertJsonToXml_CustomRootName()
        {
            Assert.Equal("Invoice", XmlReportAdapter.ConvertJsonToXml("{}", "Invoice").Root!.Name.LocalName);
        }

        [Theory]
        [InlineData("")]
        [InlineData("   ")]
        public void ConvertJsonToXml_Blank_Throws(string json)
        {
            Assert.Throws<ArgumentException>(() => XmlReportAdapter.ConvertJsonToXml(json));
        }

        [Fact]
        public void ConvertJsonToXml_InvalidJson_Throws()
        {
            Assert.ThrowsAny<JsonException>(() => XmlReportAdapter.ConvertJsonToXml("{not json"));
        }

        [Fact]
        public void Adapter_LetsClientUseThirdPartyXmlGeneratorThroughJsonInterface()
        {
            IReportGenerator generator = new XmlReportAdapter(new ThirdPartyXmlReportGenerator());

            string report = generator.Generate("""{"orderId": 1, "items": ["x", "y"]}""");

            Assert.StartsWith("[XML REPORT] <Report> with 3 field(s)", report);
            Assert.Contains("<orderId>1</orderId>", report);
        }

        [Fact]
        public void Adapter_NullAdaptee_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => new XmlReportAdapter(null!));
        }

        [Fact]
        public void ThirdParty_DocumentWithoutRoot_Throws()
        {
            Assert.Throws<ArgumentException>(() => new ThirdPartyXmlReportGenerator().CreateReport(new XDocument()));
        }

        [Fact]
        public void AdapterDemo_Run_PrintsXmlReport()
        {
            string output = ConsoleCapture.Run(AdapterDemo.Run);
            Assert.Contains("[XML REPORT] <Report> with 5 field(s)", output);
            Assert.Contains("<customer>Asha</customer>", output);
        }
    }

    // Task 3.9b - Facade
    public class FacadeTests
    {
        private readonly InventoryService _inventory = new(new Dictionary<string, int> { ["Laptop"] = 3 });
        private readonly PaymentService _payment = new(1000m);
        private readonly ShippingService _shipping = new();
        private OrderFacade Facade => new(_inventory, _payment, _shipping);

        [Fact]
        public void PlaceOrder_SingleCall_DrivesAllThreeSubsystems()
        {
            OrderResult result = ConsoleCapture.WithCulture(() => Facade.PlaceOrder("Laptop", 2, 300m, "Chennai"));

            Assert.True(result.Success);
            Assert.Equal("TRK1000", result.TrackingNumber);
            Assert.Equal(1, _inventory.GetStock("Laptop"));        // inventory reserved
            Assert.Equal(400m, _payment.Balance);                  // payment charged
            Assert.Equal("TRK1000: 2 x Laptop -> Chennai", Assert.Single(_shipping.Shipments)); // shipped
            Assert.Equal("Order placed: 2 x Laptop for 600.00", result.Message);
        }

        [Fact]
        public void PlaceOrder_OutOfStock_TouchesNothingElse()
        {
            OrderResult result = Facade.PlaceOrder("Laptop", 10, 1m, "X");

            Assert.False(result.Success);
            Assert.Contains("Out of stock", result.Message);
            Assert.Equal(1000m, _payment.Balance);
            Assert.Empty(_shipping.Shipments);
        }

        [Fact]
        public void PlaceOrder_PaymentDeclined_ReleasesStock()
        {
            OrderResult result = Facade.PlaceOrder("Laptop", 1, 5000m, "X");

            Assert.False(result.Success);
            Assert.Contains("declined", result.Message);
            Assert.Equal(3, _inventory.GetStock("Laptop"));
            Assert.Empty(_shipping.Shipments);
        }

        [Theory]
        [InlineData(0)]
        [InlineData(-1)]
        public void PlaceOrder_NonPositiveQuantity_Fails(int qty)
        {
            Assert.False(Facade.PlaceOrder("Laptop", qty, 1m, "X").Success);
        }

        [Fact]
        public void Facade_NullSubsystem_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => new OrderFacade(null!, _payment, _shipping));
            Assert.Throws<ArgumentNullException>(() => new OrderFacade(_inventory, null!, _shipping));
            Assert.Throws<ArgumentNullException>(() => new OrderFacade(_inventory, _payment, null!));
        }

        [Fact]
        public void Inventory_ReserveWithoutStock_Throws_AndUnknownProductIsZero()
        {
            var inventory = new InventoryService();
            Assert.Equal(0, inventory.GetStock("Ghost"));
            Assert.Throws<InvalidOperationException>(() => inventory.Reserve("Ghost", 1));
            inventory.Release("Ghost", 2);
            Assert.Equal(2, inventory.GetStock("ghost"));
        }

        [Fact]
        public void Shipping_TrackingNumbersIncrement()
        {
            Assert.Equal("TRK1000", _shipping.Ship("A", 1, "X"));
            Assert.Equal("TRK1001", _shipping.Ship("B", 1, "Y"));
        }

        [Fact]
        public void FacadeDemo_Run_ShowsSuccessAndFailures()
        {
            string output = ConsoleCapture.Run(FacadeDemo.Run);

            Assert.Contains("OK   Order placed: 1 x Laptop for 60000.00 [TRK1000]", output);
            Assert.Contains("FAIL Out of stock: Laptop", output);
            Assert.Contains("FAIL Payment of 60000.00 declined", output);
            Assert.Contains("Laptop stock left: 1, Phone stock left: 5", output);
        }

        [Fact]
        public void Main_RunsAllDemos()
        {
            string output = ConsoleCapture.Run(() => Program.Main(Array.Empty<string>()));

            Assert.Contains("=== Task 3.7", output);
            Assert.Contains("=== Task 3.8", output);
            Assert.Contains("Adapter", output);
            Assert.Contains("Facade", output);
            Assert.Contains("PATTERN-NOTES.md", output);
        }

        [Fact]
        public void PatternNotes_CoverAllEightPatterns()
        {
            string path = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory,
                "..", "..", "..", "..", "..", "Strategy&Repository&Adapter", "PATTERN-NOTES.md"));
            string notes = File.ReadAllText(path);

            foreach (string pattern in new[] { "Builder", "Prototype", "Decorator", "Command",
                         "Template Method", "Mediator", "Chain of Responsibility", "State" })
                Assert.Contains($"## {pattern}", notes);
            Assert.Equal(8, notes.Split("**Use case:**").Length - 1);
        }
    }
}

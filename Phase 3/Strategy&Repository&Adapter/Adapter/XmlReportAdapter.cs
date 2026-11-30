// Task 3.9a - Adapter: our app produces JSON; a third-party report generator only accepts XML.
using System.Text.Json;
using System.Xml.Linq;

namespace StrategyRepositoryAdapter.Adapter
{
    // TARGET: the interface our application code wants to use.
    public interface IReportGenerator
    {
        string Generate(string jsonData);
    }

    // ADAPTEE: third-party class we cannot change; it speaks XML only.
    public class ThirdPartyXmlReportGenerator
    {
        public string CreateReport(XDocument xml)
        {
            XElement root = xml.Root ?? throw new ArgumentException("XML has no root element.");
            int fields = root.Descendants().Count(e => !e.HasElements);
            return $"[XML REPORT] <{root.Name}> with {fields} field(s)\n{xml}";
        }
    }

    // ADAPTER: implements the target, translates JSON -> XML, and delegates to the adaptee.
    public class XmlReportAdapter : IReportGenerator
    {
        private readonly ThirdPartyXmlReportGenerator _generator;

        public XmlReportAdapter(ThirdPartyXmlReportGenerator generator) =>
            _generator = generator ?? throw new ArgumentNullException(nameof(generator));

        public string Generate(string jsonData) => _generator.CreateReport(ConvertJsonToXml(jsonData));

        public static XDocument ConvertJsonToXml(string json, string rootName = "Report")
        {
            if (string.IsNullOrWhiteSpace(json))
                throw new ArgumentException("JSON is required.", nameof(json));
            using JsonDocument doc = JsonDocument.Parse(json);
            return new XDocument(ToElement(rootName, doc.RootElement));
        }

        private static XElement ToElement(string name, JsonElement value) => value.ValueKind switch
        {
            JsonValueKind.Object => new XElement(name,
                value.EnumerateObject().Select(p => ToElement(p.Name, p.Value))),
            JsonValueKind.Array => new XElement(name,
                value.EnumerateArray().Select(item => ToElement("Item", item))),
            JsonValueKind.Null => new XElement(name),
            JsonValueKind.String => new XElement(name, value.GetString()),
            _ => new XElement(name, value.GetRawText())     // numbers, true/false
        };
    }

    public static class AdapterDemo
    {
        public static void Run()
        {
            const string json = """
                {"orderId": 501, "customer": "Asha", "paid": true, "items": ["Keyboard", "Mouse"]}
                """;
            IReportGenerator generator = new XmlReportAdapter(new ThirdPartyXmlReportGenerator());
            Console.WriteLine(generator.Generate(json));
        }
    }
}

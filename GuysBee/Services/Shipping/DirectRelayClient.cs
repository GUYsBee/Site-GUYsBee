using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Xml;
using System.Xml.Linq;
using GuysBee.Services.Shop;

namespace GuysBee.Services.Shipping;

public sealed class DirectRelayClient(IHttpClientFactory http, ILogger<DirectRelayClient> logger)
{
    private static readonly XNamespace Soap = "http://schemas.xmlsoap.org/soap/envelope/";
    private static readonly XNamespace MondialRelay = "http://www.mondialrelay.fr/webservice/";
    private static readonly XNamespace Chronopost = "http://cxf.rechercheBt.soap.chronopost.fr/";

    public Task<IReadOnlyList<RelayPoint>> SearchAsync(DirectRelayCarrier carrier, DirectRelayConnection connection,
        RelaySearch search, CancellationToken cancellationToken) => carrier switch
    {
        DirectRelayCarrier.MondialRelay => SearchMondialRelayAsync(connection, search, cancellationToken),
        DirectRelayCarrier.Chronopost => SearchChronopostAsync(connection, search, cancellationToken),
        DirectRelayCarrier.Colissimo => SearchColissimoAsync(connection, search, cancellationToken),
        _ => throw new ArgumentOutOfRangeException(nameof(carrier))
    };

    private async Task<IReadOnlyList<RelayPoint>> SearchMondialRelayAsync(DirectRelayConnection connection,
        RelaySearch search, CancellationToken ct)
    {
        const string operation = "WSI4_PointRelais_Recherche";
        string[] names = ["Enseigne", "Pays", "NumPointRelais", "Ville", "CP", "Latitude", "Longitude",
            "Taille", "Poids", "Action", "DelaiEnvoi", "RayonRecherche", "TypeActivite", "NACE", "NombreResultats"];
        string[] values = [connection.Account!, "FR", "", "", search.PostalCode, "", "", "", Grams(search), "24R",
            "", "", "", "", "20"];
        // Mondial Relay requires MD5 of the ordered SOAP field values followed by the private key.
        var signature = Convert.ToHexString(MD5.HashData(Encoding.UTF8.GetBytes(string.Concat(values) + connection.Secret)));
        var args = names.Zip(values, (name, value) => new XElement(MondialRelay + name, value))
            .Append(new XElement(MondialRelay + "Security", signature));
        var response = await SendSoapAsync("https://api.mondialrelay.com/Web_Services.asmx", MondialRelay + operation,
            MondialRelay.NamespaceName + operation, args, ct);
        var result = response.Element(MondialRelay + (operation + "Result"));
        var status = result?.Element(MondialRelay + "STAT")?.Value;
        if (status == "88") return [];
        if (status != "0") throw new XmlException("Mondial Relay a refusé la recherche.");

        return ReadXmlPoints(result!.Element(MondialRelay + "PointsRelais")?.Elements(MondialRelay + "PointRelais_Details") ?? [],
            MondialRelay, "Num", "LgAdr1", ["LgAdr2", "LgAdr3", "LgAdr4"], "CP", "Ville");
    }

    private async Task<IReadOnlyList<RelayPoint>> SearchChronopostAsync(DirectRelayConnection connection, RelaySearch search,
        CancellationToken ct)
    {
        const string operation = "recherchePointChronopostInter";
        var args = new Dictionary<string, string?>
        {
            ["accountNumber"] = connection.Account, ["password"] = connection.Secret,
            ["address"] = search.Address, ["zipCode"] = search.PostalCode, ["city"] = search.City,
            ["countryCode"] = "FR", ["productCode"] = connection.ProductCode, ["service"] = connection.ServiceCode,
            ["weight"] = Kilograms(search), ["shippingDate"] = ShippingDate(search),
            ["maxPointChronopost"] = "20", ["holidayTolerant"] = "0", ["language"] = "FR"
        };
        var response = await SendSoapAsync("https://www.chronopost.fr/recherchebt-ws-cxf/PointRelaisServiceWS",
            Chronopost + operation, "", args.Where(arg => !string.IsNullOrWhiteSpace(arg.Value))
                .Select(arg => new XElement(arg.Key, arg.Value)), ct);
        var result = response.Element("return");
        if (result?.Element("errorCode")?.Value != "0")
            throw new XmlException("Chronopost a refusé la recherche.");
        return ReadXmlPoints(result.Elements("listePointRelais").Where(point => point.Element("actif")?.Value is "true" or "1"),
            XNamespace.None, "identifiant", "nom", ["adresse1", "adresse2", "adresse3"], "codePostal", "localite");
    }

    private async Task<IReadOnlyList<RelayPoint>> SearchColissimoAsync(DirectRelayConnection connection,
        RelaySearch search, CancellationToken ct)
    {
        var client = http.CreateClient("direct-relays");
        using var response = await client.PostAsJsonAsync(
            "https://ws.colissimo.fr/pointretrait-ws-cxf/rest/v2/pointretrait/findRDVPointRetraitAcheminement",
            new
            {
                apiKey = connection.Secret, address = search.Address ?? "", zipCode = search.PostalCode, city = search.City,
                countryCode = "FR", weight = Grams(search), shippingDate = ShippingDate(search),
                filterRelay = search.WeightGrams > 20000 ? "0" : "1", optionInter = "0", lang = "FR", origin = "CMS"
            }, ct);
        response.EnsureSuccessStatusCode();
        var result = await response.Content.ReadFromJsonAsync<ColissimoResult>(ct);
        if (result?.ErrorCode is 203 or 300 or 301) return [];
        if (result?.ErrorCode != 0) throw new JsonException("Colissimo a refusé la recherche.");
        return (result.ListePointRetraitAcheminement ?? []).Where(p => p is { CongesTotal: false })
            .Select(p => MakePoint(p!.Identifiant, p.Nom, [p.Adresse1, p.Adresse2, p.Adresse3], p.CodePostal, p.Localite))
            .OfType<RelayPoint>().DistinctBy(p => p.Code).ToList();
    }

    private async Task<XElement> SendSoapAsync(string url, XName operation, string action, IEnumerable<XElement> args,
        CancellationToken ct)
    {
        var envelope = new XElement(Soap + "Envelope", new XElement(Soap + "Body", new XElement(operation, args)));
        using var request = new HttpRequestMessage(HttpMethod.Post, url)
        {
            Content = new StringContent(envelope.ToString(SaveOptions.DisableFormatting), Encoding.UTF8, "text/xml")
        };
        request.Headers.Add("SOAPAction", $"\"{action}\"");
        using var response = await http.CreateClient("direct-relays").SendAsync(request, ct);
        response.EnsureSuccessStatusCode();
        await using var stream = await response.Content.ReadAsStreamAsync(ct);
        using var reader = XmlReader.Create(stream, new XmlReaderSettings
        {
            Async = true, DtdProcessing = DtdProcessing.Prohibit, MaxCharactersInDocument = 2_000_000
        });
        var document = await XDocument.LoadAsync(reader, LoadOptions.None, ct);
        return document.Root?.Element(Soap + "Body")?.Element(operation.Namespace + (operation.LocalName + "Response"))
            ?? throw new XmlException("Réponse SOAP de recherche de relais non reconnue.");
    }

    private List<RelayPoint> ReadXmlPoints(IEnumerable<XElement> points, XNamespace ns, string id, string name,
        string[] streets, string postcode, string city) => points
        .Select(p => MakePoint(p.Element(ns + id)?.Value, p.Element(ns + name)?.Value,
            streets.Select(s => p.Element(ns + s)?.Value), p.Element(ns + postcode)?.Value, p.Element(ns + city)?.Value))
        .OfType<RelayPoint>().DistinctBy(p => p.Code).ToList();

    private RelayPoint? MakePoint(string? id, string? name, IEnumerable<string?> streetLines, string? postcode, string? city)
    {
        var street = string.Join(", ", streetLines.Where(s => !string.IsNullOrWhiteSpace(s)).Select(s => s!.Trim()));
        if (string.IsNullOrWhiteSpace(id) || string.IsNullOrWhiteSpace(name) || street.Length == 0 ||
            string.IsNullOrWhiteSpace(postcode) || string.IsNullOrWhiteSpace(city))
        {
            logger.LogWarning("Point relais incomplet ignoré dans une réponse transporteur.");
            return null;
        }
        return new(id.Trim(), name.Trim(), $"{street}, {postcode.Trim()} {city.Trim()}");
    }

    private static string Grams(RelaySearch search) => Math.Max(search.WeightGrams, 1).ToString(CultureInfo.InvariantCulture);
    private static string Kilograms(RelaySearch search) => (Math.Max(search.WeightGrams, 1) / 1000m).ToString("0.###", CultureInfo.InvariantCulture);
    private static string ShippingDate(RelaySearch search) =>
        DateTime.Today.AddDays(Math.Clamp(search.PreparationDays, 0, 365)).ToString("dd/MM/yyyy", CultureInfo.InvariantCulture);

    private sealed record ColissimoResult(int? ErrorCode, List<ColissimoPoint?>? ListePointRetraitAcheminement);
    private sealed record ColissimoPoint(string? Identifiant, string? Nom, string? Adresse1, string? Adresse2,
        string? Adresse3, string? CodePostal, string? Localite, bool CongesTotal);
}

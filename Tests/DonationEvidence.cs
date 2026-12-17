namespace StardewCompanion;

// The audit receives identifiers and selected static attributes from the
// installed definitions. All quantities, producers and locations are invented.
internal sealed class DonationEvidence
{
    private sealed record Data(string Id, string Type, int Category, string[] Tags);
    private readonly Dictionary<string, Data> records = new(StringComparer.Ordinal);

    internal DonationEvidence(string path)
    {
        foreach (string row in File.ReadLines(path))
        {
            var fields = row.Split('\t');
            if (fields.Length != 5 || fields[0] is not ("O" or "P" or "S") ||
                !fields[3].StartsWith("cat", StringComparison.Ordinal))
                throw new InvalidDataException("Bad donation evidence");
            string id = $"({fields[0]}){fields[1]}";
            records.Add(id, new(id, fields[2], int.Parse(fields[3][3..]), fields[4].Split(',')));
        }
    }

    internal Func<Requirement>? Sample(Stock stock, string form, int quantity)
    {
        string tag = form switch
        {
            "Juice" => "juice_item, preserve_sheet_index_192",
            "Vegetable" => "!forage_item, category_vegetable, quality_gold",
            _ => form.Replace('.', '/')
        };
        if (DonationRule.Parse(tag) is not { } rule) return null;
        bool Match(Lot item) => records.TryGetValue(item.Id, out var data) && (data.Type == "Clothing"
            ? rule.Clothing(item.Id) : rule.Matches(item, data.Tags, data.Category, data.Type));
        Lot? example = records.Values.Select(data =>
            new Lot(data.Id, quantity, form == "Vegetable" ? 2 : 0, data.Category, "Sample", "", "Bag", true)
                { PlainObject = data.Type == "Basic", JuiceParent = form == "Juice" ? "192" : null,
                    Wine = form == "wine_item" && data.Id == "(O)348" })
            .FirstOrDefault(Match);
        if (example == null) return null;
        stock.Add(example);
        return () => stock.Donation(rule.Label, quantity, Match)!;
    }
}

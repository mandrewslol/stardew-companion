namespace StardewCompanion;

// Never evaluate general content tokens as a side effect of scanning an item.
internal static class DisplayText
{
    public static string Read(string? text, string fallback, Func<string, string?> localize)
    {
        if (string.IsNullOrWhiteSpace(text)) return fallback;
        const string prefix = "[LocalizedText ";
        if (text.StartsWith(prefix, StringComparison.Ordinal) && text.EndsWith(']'))
        {
            string address = text[prefix.Length..^1];
            if (address.StartsWith("Strings\\", StringComparison.OrdinalIgnoreCase) &&
                address.Count(c => c == ':') == 1 && !address.Contains("..") &&
                address.All(c => char.IsLetterOrDigit(c) || c is '\\' or ':' or '_' or '-' or '.' or ' '))
            {
                string? resolved = localize(address);
                if (!string.IsNullOrWhiteSpace(resolved) && resolved != address && !resolved.Contains('[')) return resolved;
            }
            return fallback;
        }
        return text.Contains('[') ? fallback : text;
    }
}

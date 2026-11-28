using System.Text.RegularExpressions;

namespace TeachBackAI.Web.Services;

public sealed class AnswerLanguageException : Exception { }

public static class AnswerLanguage
{
    // Technical notation can appear on its own or inside a Kazakh sentence.
    private static readonly HashSet<string> TechnicalTerms = new(StringComparer.OrdinalIgnoreCase)
    {
        "IP", "IPv4", "IPv6", "MAC", "ARP", "DHCP", "DNS", "CIDR", "NAT", "TTL",
        "m", "s", "km", "cm", "kg", "g", "mol", "L", "N", "H2O", "CO2", "x", "CPU", "FIFO", "LRU", "Ethernet", "KiB", "ms", "A", "B", "C", "R1", "R2",
        "break", "continue", "foreach", "for", "while", "do", "int", "true", "false"
    };

    public static bool HasEnglishWords(string answer)
    {
        // Ignore notation (numbers, punctuation and known technical tokens).
        // One English word is enough to reject an English-only short answer.
        int latin = 0, cyrillic = 0;
        foreach (Match word in Regex.Matches(answer, @"\p{L}[\p{L}\p{Nd}]*"))
        {
            if (TechnicalTerms.Contains(word.Value)) continue;
            if (word.Value.Any(char.IsAsciiLetter)) latin++;
            else if (word.Value.Any(c => c is >= '\u0400' and <= '\u04ff')) cyrillic++;
        }
        return latin > cyrillic;
    }
}

using System.Text.RegularExpressions;
using PortfolioExplainer.Domain.Attribution;

namespace PortfolioExplainer.Application.Explanations.Checks;

/// <summary>
/// Finds subjects that a text moves the wrong way, such as "Bitcoin rose" when it fell.
/// It reads the words between one subject and the next. An unusual sentence can be rejected by mistake, which is
/// safe because the template replaces it, but a direction in words that are not listed here goes unnoticed.
/// </summary>
public static partial class DirectionChecker
{
    private const string Portfolio = "portfolio";
    private const string ExchangeRates = "exchange rates";

    /// <returns>The names of the holdings, "portfolio" or "exchange rates".</returns>
    public static IReadOnlyList<string> FindWrongDirections(string text, AttributionReport report)
    {
        var directions = report.Contributions.ToDictionary(
            c => c.Name, c => Math.Sign(c.Change), StringComparer.OrdinalIgnoreCase);

        return SentenceEnd().Split(text)
            .SelectMany(sentence => SplitBySubject(sentence, directions.Keys))
            .Where(part => IsWrong(part.Subject, part.Words))
            .Select(part => part.Subject)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

        bool IsWrong(string subject, string words) => subject switch
        {
            Portfolio => Contradicts(words, Math.Sign(report.Change), TotalUp(), TotalDown()),
            ExchangeRates => Contradicts(
                words, Math.Sign(report.Contributions.Sum(c => c.CurrencyEffect)), RatesUp(), RatesDown()),
            _ => Contradicts(words, directions[subject], Up(), Down()),
        };
    }

    private static bool Contradicts(string words, int direction, Regex up, Regex down) =>
        (direction <= 0 && up.IsMatch(words)) || (direction >= 0 && down.IsMatch(words));

    /// <summary>Gives each subject the words that follow it, up to the next subject or a word like "while".</summary>
    private static IEnumerable<(string Subject, string Words)> SplitBySubject(string sentence, IEnumerable<string> names)
    {
        // Longest first, so a name is not mistaken for a shorter one inside it.
        var holdings = string.Join("|", names.OrderByDescending(n => n.Length).Select(Regex.Escape));
        var subjects = Regex.Matches(
            sentence,
            $@"\b(?:(?<holding>{holdings})|(?<rates>exchange[ -]rates?|currenc(?:y|ies))|(?<portfolio>portfolio)(?!['’]s return))\b",
            RegexOptions.IgnoreCase);

        for (var i = 0; i < subjects.Count; i++)
        {
            var start = subjects[i].Index + subjects[i].Length;
            var end = i + 1 < subjects.Count ? subjects[i + 1].Index : sentence.Length;
            var subject = subjects[i].Groups["holding"].Success ? subjects[i].Value
                : subjects[i].Groups["rates"].Success ? ExchangeRates
                : Portfolio;
            yield return (subject, Contrast().Split(sentence[start..end])[0]);
        }
    }

    private const string UpWords =
        "rose|rises?|rising|risen|gained|gaining|increas(?:e[sd]?|ing)|climb(?:s|ed|ing)?|grew|grow(?:s|ing|n|th)?|" +
        "jump(?:s|ed|ing)?|(?:was|were|is|are|ended|closed|went) up|a (?:\\w+ )?gain of";

    private const string DownWords =
        "fell|falls?|falling|fallen|lost|los(?:es|ing)|decreas(?:e[sd]?|ing)|declin(?:e[sd]?|ing)|drop(?:s|ped|ping)?|" +
        "slid|sank|shrank|(?:was|were|is|are|ended|closed|went) down|a (?:\\w+ )?loss of";

    [GeneratedRegex(@"[.;!?](?=\s|$)|\n")]
    private static partial Regex SentenceEnd();

    [GeneratedRegex(@"\b(?:while|whereas|although|though|despite)\b", RegexOptions.IgnoreCase)]
    private static partial Regex Contrast();

    [GeneratedRegex($@"\b(?:{UpWords})\b", RegexOptions.IgnoreCase)]
    private static partial Regex TotalUp();

    [GeneratedRegex($@"\b(?:{DownWords})\b", RegexOptions.IgnoreCase)]
    private static partial Regex TotalDown();

    // A holding also adds to the return or takes something off it.
    [GeneratedRegex($@"\b(?:{UpWords}|add(?:s|ed|ing)?|pushed|lifted|boosted)\b", RegexOptions.IgnoreCase)]
    private static partial Regex Up();

    [GeneratedRegex($@"\b(?:{DownWords}|took|tak(?:es|ing)|cost|remov(?:ed|ing)|pulled|dragged)\b", RegexOptions.IgnoreCase)]
    private static partial Regex Down();

    // Here "reduced" says nothing by itself: reducing a loss helps and reducing a gain hurts.
    [GeneratedRegex(@"\b(?:add(?:s|ed|ing)?|help(?:ed|ing)|boosted|(?:soften(?:ed|ing)|reduc(?:ed|ing)|limit(?:ed|ing)) the loss)\b", RegexOptions.IgnoreCase)]
    private static partial Regex RatesUp();

    [GeneratedRegex(@"\b(?:cost|took|taking|hurt|(?:reduc(?:ed|ing)|limit(?:ed|ing)) the gain|(?:increas|deepen|worsen)(?:ed|ing) the loss)\b", RegexOptions.IgnoreCase)]
    private static partial Regex RatesDown();
}

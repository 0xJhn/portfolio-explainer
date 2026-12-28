namespace PortfolioExplainer.Domain.Markets;

public static class MonthEnds
{
    /// <summary>The last day of the most recent completed months, oldest first.</summary>
    public static IReadOnlyList<DateOnly> Last(int count, DateTimeOffset now)
    {
        // Give price sources an hour after midnight UTC to publish the last closing price.
        var today = DateOnly.FromDateTime(now.UtcDateTime.AddHours(-1));
        var thisMonth = new DateOnly(today.Year, today.Month, 1);
        return Enumerable.Range(0, count).Select(i => thisMonth.AddMonths(i - count + 1).AddDays(-1)).ToList();
    }
}

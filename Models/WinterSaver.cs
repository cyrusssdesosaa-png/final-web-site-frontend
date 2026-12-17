namespace WallyWombatsPublic_MVC.Models;

/// <summary>
/// Winter Saver Special (David, Dec 2026): $50 off weekday party packages (code WINTER50)
/// and $100 off weekend party packages (code WINTER100), Dec 15, 2026 through Mar 31, 2027,
/// at all 3 locations. The splash popup and strikethrough prices switch off automatically
/// after March 31, 2027 (Las Vegas / Pacific time).
/// </summary>
public static class WinterSaver
{
    public static readonly DateTime StartsOn = new(2026, 12, 15);
    public static readonly DateTime EndsOn = new(2027, 3, 31);

    public const string WeekdayCode = "WINTER50";
    public const string WeekendCode = "WINTER100";
    public const decimal WeekdayDiscount = 50m;
    public const decimal WeekendDiscount = 100m;

    public static DateTime PacificNow()
    {
        TimeZoneInfo tz;
        try
        {
            tz = TimeZoneInfo.FindSystemTimeZoneById("America/Los_Angeles");
        }
        catch (Exception)
        {
            try { tz = TimeZoneInfo.FindSystemTimeZoneById("Pacific Standard Time"); }
            catch (Exception) { tz = TimeZoneInfo.Utc; }
        }
        return TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, tz);
    }

    public static bool IsActive(HttpContext? context = null) => IsActiveOn(PacificNow().Date);

    public static bool IsActiveOn(DateTime pacificDate) =>
        pacificDate.Date >= StartsOn && pacificDate.Date <= EndsOn;

    public static bool IsWeekend(string? category) =>
        string.Equals(category?.Trim(), "Weekend", StringComparison.OrdinalIgnoreCase);

    public static bool IsPartyCategory(string? category) =>
        string.Equals(category?.Trim(), "Weekdays", StringComparison.OrdinalIgnoreCase) || IsWeekend(category);

    public static decimal DiscountFor(string? category) => IsWeekend(category) ? WeekendDiscount : WeekdayDiscount;

    public static string CodeFor(string? category) => IsWeekend(category) ? WeekendCode : WeekdayCode;

    /// <summary>Sale price, or null when the promo does not apply to this row.</summary>
    public static decimal? SalePrice(string? category, decimal price)
    {
        if (!IsPartyCategory(category)) return null;
        var sale = price - DiscountFor(category);
        return sale > 0 ? sale : null;
    }

    /// <summary>
    /// David's new Birthday Packages "What's included" list (Winter Saver Specials doc, Dec 15, 2026).
    /// Typos fixed: ballons -> balloons, table clothes -> tablecloths.
    /// </summary>
    public static readonly string[] Inclusions =
    {
        "2 hours in a private party room",
        "Party coordinator and personal party host to attend to your needs",
        "Themed party decorations including balloons, tablecloths, plates & napkins",
        "Customized display with the theme and birthday celebrant's name",
        "Special Birthday Chair",
        "Room setup and cleanup is included – Nothing for you to worry about",
        "Your choice of soda, lemonade, fruit punch & water",
        "Pizza with your choice of up to 2 toppings (2, 4, 6 or 8 depending on the party size)",
        "FREE admission for the birthday celebrant",
        "FREE Gift for the birthday celebrant",
        "FREE Wally Wombats grip socks for each child",
        "2 Adults are admitted FREE for each child",
        "Wally Wombats invitations will be emailed, so you can forward to attendees with RSVP and sign in link",
        "All day play for all attendees – arrive early and make the most of your day",
        "Many options are available to upgrade your package and will be discussed with our coordinator",
        "Weekend parties include Goodie Bags for each child",
        "Outside food and birthday cakes are allowed into the party room",
        "$175 deposit required to confirm your date and time"
    };
}

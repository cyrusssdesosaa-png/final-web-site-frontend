using System.ComponentModel.DataAnnotations;
using System.Globalization;
using System.Text.RegularExpressions;

namespace WallyWombatsPublic_MVC.Models;

/// <summary>
/// A physical Wally Wombats indoor-playground location. Mirror of the admin
/// Location class — Jerickson's convention is a separate copy per project.
/// </summary>
public class Location
{
    public int Id { get; set; }

    [Required, StringLength(50)]
    public string Slug { get; set; } = string.Empty;

    [Required, StringLength(100)]
    public string Name { get; set; } = string.Empty;

    [StringLength(300)]
    public string? Address { get; set; }

    [StringLength(30)]
    public string? Phone { get; set; }

    [StringLength(100)]
    public string? Email { get; set; }

    [StringLength(50)]
    public string? HoursMonFri { get; set; }

    [StringLength(50)]
    public string? HoursSatSun { get; set; }

    [StringLength(500)]
    public string? WaiverUrl { get; set; }

    [StringLength(500)]
    public string? TicketsUrl { get; set; }

    [StringLength(500)]
    public string? YoutubeUrl { get; set; }

    [StringLength(500)]
    public string? HeroImageUrl { get; set; }

    [StringLength(1000)]
    public string? MapEmbedUrl { get; set; }

    public bool IsActive { get; set; } = true;

    public int SortOrder { get; set; }

    public double? Latitude { get; set; }

    public double? Longitude { get; set; }

    public bool ShowPromo { get; set; }

    [StringLength(200)]
    public string? PromoHeadline { get; set; }

    [StringLength(2000)]
    public string? PromoBody { get; set; }

    public bool UsesThuSunSplit => string.Equals(Slug, "bullhead-city", StringComparison.OrdinalIgnoreCase);

    public string WeekdayHoursLabel => UsesThuSunSplit ? "Mon-Thu" : "Mon-Fri";

    public string WeekendHoursLabel => UsesThuSunSplit ? "Fri-Sun" : "Sat-Sun";

    public string WeekdayHoursLongLabel => UsesThuSunSplit ? "Monday - Thursday" : "Monday - Friday";

    public string WeekendHoursLongLabel => UsesThuSunSplit ? "Friday - Sunday" : "Saturday - Sunday";

    public List<string> SchemaOpeningHours()
    {
        var list = new List<string>();
        var wk = FormatSchemaRange(UsesThuSunSplit ? "Mo-Th" : "Mo-Fr", HoursMonFri);
        var we = FormatSchemaRange(UsesThuSunSplit ? "Fr-Su" : "Sa-Su", HoursSatSun);
        if (wk != null) list.Add(wk);
        if (we != null) list.Add(we);
        return list;
    }

    private static string? FormatSchemaRange(string days, string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw)) return null;
        var m = Regex.Match(raw, @"(\d{1,2}:\d{2}\s*[ap]m)\s*[-–—]\s*(\d{1,2}:\d{2}\s*[ap]m)", RegexOptions.IgnoreCase);
        if (m.Success
            && DateTime.TryParse(m.Groups[1].Value, CultureInfo.InvariantCulture, DateTimeStyles.None, out var start)
            && DateTime.TryParse(m.Groups[2].Value, CultureInfo.InvariantCulture, DateTimeStyles.None, out var end))
        {
            return $"{days} {start:HH:mm}-{end:HH:mm}";
        }
        return $"{days} {raw.Trim()}";
    }
}

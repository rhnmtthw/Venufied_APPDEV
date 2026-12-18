namespace Venufied_APPDEV.Models;

public static class VenueTourCatalog
{
    private const string GymnasiumTourUrl = "https://momento360.com/e/u/47b51f7da4cb4f4ea53555be25c3841e?utm_campaign=embed&utm_source=other&utm_medium=embed&heading=0&pitch=0&field-of-view=75&size=medium&display-plan=true";

    public static string? For(Venue venue) =>
        venue.Name.Contains("Gymnasium", StringComparison.OrdinalIgnoreCase)
            ? GymnasiumTourUrl
            : null;
}

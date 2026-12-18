namespace Venufied_APPDEV.Models;

public static class VenueTourCatalog
{
    private const string GymnasiumTourUrl = "https://momento360.com/e/u/47b51f7da4cb4f4ea53555be25c3841e?utm_campaign=embed&utm_source=other&utm_medium=embed&heading=0&pitch=0&field-of-view=75&size=medium&display-plan=true";
    private const string AmphitheatreTourUrl = "https://momento360.com/e/u/c2fa8b1fd8f949a0bcaae1957973c658?utm_campaign=embed&utm_source=other&utm_medium=embed&heading=-402.48&pitch=11.59&field-of-view=72&size=medium&display-plan=true";

    public static string? For(Venue venue)
    {
        if (venue.Name.Contains("Gymnasium", StringComparison.OrdinalIgnoreCase))
            return GymnasiumTourUrl;

        if (venue.Name.Contains("Ampitheatre", StringComparison.OrdinalIgnoreCase)
            || venue.Name.Contains("Amphitheatre", StringComparison.OrdinalIgnoreCase))
            return AmphitheatreTourUrl;

        return null;
    }
}

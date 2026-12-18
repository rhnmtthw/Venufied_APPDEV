namespace Venufied_APPDEV.Models;

public static class VenuePhotoCatalog
{
    public static IReadOnlyList<string> For(Venue venue)
    {
        var name = venue.Name;

        if (name.Contains("Balagtas", StringComparison.OrdinalIgnoreCase))
            return Photos("balagtas1", "balagtas2", "balagtas3");

        if (name.Contains("Gymnasium", StringComparison.OrdinalIgnoreCase))
            return Photos("gym1", "gym2", "gym3");

        if (name.Contains("Conference Room", StringComparison.OrdinalIgnoreCase))
            return Photos("conference1", "conference2");

        if (name.Contains("Interfaith", StringComparison.OrdinalIgnoreCase))
            return Photos("interfaith2");

        if (name.Contains("Tennis", StringComparison.OrdinalIgnoreCase))
            return Photos("outdoorsports2", "outdoorsports5", "outdoorsports6");

        if (name.Contains("Open Court", StringComparison.OrdinalIgnoreCase))
            return Photos("outdoorsports1", "outdoorsports4");

        if (name.Contains("NDC Basketball Court", StringComparison.OrdinalIgnoreCase))
            return Photos("indoorsports1", "indoorsports2");

        if (name.Contains("Computer Laboratory", StringComparison.OrdinalIgnoreCase))
            return Photos("modernspaces2", "modernspaces3");

        if (name.Contains("Function Rooms", StringComparison.OrdinalIgnoreCase))
            return Photos("modernspaces1", "modernspaces4", "modernspaces5", "modernspaces6");

        if (name.Contains("Manila Room", StringComparison.OrdinalIgnoreCase))
            return Photos("mateo1", "mateo2");

        if (name.Contains("Cebu Room", StringComparison.OrdinalIgnoreCase))
            return Photos("mateo2", "mateo1");

        return Array.Empty<string>();
    }

    private static IReadOnlyList<string> Photos(params string[] fileNames) =>
        fileNames.Select(fileName => $"/images/venues/{fileName}.jpg").ToArray();
}

namespace DomusMind.Domain.HouseholdAssets;

internal static class AssetCategories
{
    public static IReadOnlyList<string> All { get; } = Array.AsReadOnly(new[]
    {
        "Property", "Vehicle", "Appliance", "Equipment", "Wine", "Other"
    });

    public static string Require(string category)
    {
        var value = category?.Trim();
        return All.Contains(value, StringComparer.Ordinal)
            ? value!
            : throw new ArgumentException("Choose a supported asset category.", nameof(category));
    }
}

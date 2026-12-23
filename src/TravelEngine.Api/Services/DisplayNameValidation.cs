namespace TravelEngine.Api.Services;

internal static class DisplayNameValidation
{
    internal static string? ValidateAndNormalize(string? value, Dictionary<string, string[]> errors)
    {
        var displayName = value?.Trim();

        if (string.IsNullOrWhiteSpace(displayName) || displayName.Length > 100 || value!.Any(char.IsControl))
        {
            errors["displayName"] = ["Display name must contain between 1 and 100 valid characters."];

            return null;
        }

        return displayName;
    }
}

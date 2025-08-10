namespace CityWeatherDashboard.Helpers;

public static class WeatherUi
{
    // Returns Bootstrap bg/text classes based on condition
    public static string CardClass(string? condition)
    {
        if (string.IsNullOrWhiteSpace(condition)) return "bg-dark text-white";
        var c = condition.ToLowerInvariant();

        if (c.Contains("rain"))   return "bg-primary text-white";
        if (c.Contains("cloud"))  return "bg-secondary text-white";
        if (c.Contains("clear"))  return "bg-warning text-dark";
        if (c.Contains("snow"))   return "bg-info text-dark";
        if (c.Contains("storm") || c.Contains("thunder")) return "bg-dark text-white";
        if (c.Contains("mist") || c.Contains("fog") || c.Contains("haze")) return "bg-light text-dark";

        return "bg-success text-white"; // default pleasant
    }
}

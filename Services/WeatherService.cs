using System.Net.Http.Json;
using System.Text.Json;

public class WeatherService
{
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly IConfiguration _config;

    public WeatherService(IHttpClientFactory httpClientFactory, IConfiguration config)
    {
        _httpClientFactory = httpClientFactory;
        _config = config;
    }

    private string ApiKey => _config["OpenWeather:ApiKey"] ?? "";
    private string Units => _config["OpenWeather:Units"] ?? "metric";

    public async Task<CurrentWeatherDto> GetCurrentAsync(string city, CancellationToken ct = default)
    {
        var client = _httpClientFactory.CreateClient("openweather");
        var url = $"https://api.openweathermap.org/data/2.5/weather?q={Uri.EscapeDataString(city)}&appid={ApiKey}&units={Units}";
        var res = await client.GetAsync(url, ct);
        if (!res.IsSuccessStatusCode) throw await ToException(res);
        return (await res.Content.ReadFromJsonAsync<CurrentWeatherDto>(cancellationToken: ct))!;
    }

    // 5-day / 3-hour forecast -> we’ll group into daily entries (pick midday)
    public async Task<List<DailyForecast>> GetFiveDayAsync(string city, CancellationToken ct = default)
    {
        var client = _httpClientFactory.CreateClient("openweather");
        var url = $"https://api.openweathermap.org/data/2.5/forecast?q={Uri.EscapeDataString(city)}&appid={ApiKey}&units={Units}";
        var res = await client.GetAsync(url, ct);
        if (!res.IsSuccessStatusCode) throw await ToException(res);
        var data = (await res.Content.ReadFromJsonAsync<ForecastDto>(cancellationToken: ct))!;

        var byDate = data.list
            .GroupBy(i => DateOnly.FromDateTime(DateTimeOffset.FromUnixTimeSeconds(i.dt).LocalDateTime.Date))
            .OrderBy(g => g.Key)
            .Take(5);

        var days = new List<DailyForecast>();
        foreach (var g in byDate)
        {
            // try to pick ~12:00, else average
            var midday = g.OrderBy(x =>
            {
                var t = DateTimeOffset.FromUnixTimeSeconds(x.dt).LocalDateTime.TimeOfDay;
                return Math.Abs((t - new TimeSpan(12,0,0)).TotalMinutes);
            }).First();

            days.Add(new DailyForecast
            {
                Date = g.Key,
                Temp = (float)g.Average(x => x.main.temp),
                Condition = midday.weather.FirstOrDefault()?.main ?? "",
                Icon = midday.weather.FirstOrDefault()?.icon ?? "01d"
            });
        }
        return days;
    }

    private static async Task<Exception> ToException(HttpResponseMessage res)
    {
        var text = await res.Content.ReadAsStringAsync();
        return new InvalidOperationException($"OpenWeather error {((int)res.StatusCode)}: {text}");
    }
}

// DTOs (trimmed to just what we need)
public record CurrentWeatherDto(
    WeatherMain main,
    List<WeatherDesc> weather,
    Wind wind,
    string name);

public record WeatherMain(float temp, int humidity);
public record WeatherDesc(string main, string description, string icon);
public record Wind(float speed);

public class ForecastDto
{
    public List<ForecastItem> list { get; set; } = new();
}

public class ForecastItem
{
    public long dt { get; set; }
    public WeatherMain main { get; set; } = default!;
    public List<WeatherDesc> weather { get; set; } = new();
}

public class DailyForecast
{
    public DateOnly Date { get; set; }
    public float Temp { get; set; }
    public string Condition { get; set; } = "";
    public string Icon { get; set; } = "01d";
}

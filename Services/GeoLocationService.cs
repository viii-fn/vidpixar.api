using System.Text.Json;

namespace VidPixar.Api.Services;

public class GeoLocationService
{
    private readonly HttpClient _http;

    public GeoLocationService(HttpClient http)
    {
        _http = http;
    }

    public async Task<string?> GetCountryAsync(string ipAddress)
    {
        // Local/dev requests come from your own machine, not a real public
        // IP — ip-api.com can't geolocate "::1" or "127.0.0.1", so skip
        // the call entirely in that case rather than waste a request.
        if (ipAddress == "::1" || ipAddress == "127.0.0.1")
        {
            return "Local";
        }

        try
        {
            // No API key required — this is ip-api.com's whole free-tier appeal.
            var response = await _http.GetAsync($"http://ip-api.com/json/{ipAddress}?fields=status,country");
            if (!response.IsSuccessStatusCode) return null;

            var json = await response.Content.ReadAsStringAsync();
            using var doc = JsonDocument.Parse(json);
            var root = doc.RootElement;

            if (root.GetProperty("status").GetString() != "success")
            {
                return null; // e.g. private/reserved IP ranges return "fail"
            }

            return root.GetProperty("country").GetString();
        }
        catch
        {
            // Never let a geolocation hiccup break signup — country is a
            // nice-to-have for the admin page, not something worth
            // failing someone's account creation over.
            return null;
        }
    }
}
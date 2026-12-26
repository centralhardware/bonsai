using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Text;
using System.Threading.Tasks;
using Bonsai.Code.Services;
using Bonsai.Code.Services.Config;
using Newtonsoft.Json;
using Serilog;

namespace Bonsai.Areas.Admin.Logic;

/// <summary>
/// Service for looking up place names using Google Places Autocomplete.
/// </summary>
public class PlaceSuggestService
{
    private const string Url = "https://places.googleapis.com/v1/places:autocomplete";
    private const int MinQueryLength = 3;
    private const int MaxQueryLength = 200;

    public PlaceSuggestService(HttpClient http, BonsaiConfigService config, ILogger logger)
    {
        _http = http;
        _config = config;
        _logger = logger;
    }

    private readonly HttpClient _http;
    private readonly BonsaiConfigService _config;
    private readonly ILogger _logger;

    /// <summary>
    /// Returns full place names matching the query.
    /// Returns an empty list if suggestions are not configured or the lookup has failed.
    /// </summary>
    public async Task<IReadOnlyList<string>> SuggestPlacesAsync(string query)
    {
        var apiKey = _config.GetStaticConfig().GoogleMaps?.ApiKey?.Trim();
        query = query?.Trim() ?? "";

        if (string.IsNullOrEmpty(apiKey) || query.Length < MinQueryLength)
            return Array.Empty<string>();

        if (query.Length > MaxQueryLength)
            query = query.Substring(0, MaxQueryLength);

        try
        {
            var body = JsonConvert.SerializeObject(new { input = query, languageCode = LocaleProvider.GetLocaleCode() });

            using var request = new HttpRequestMessage(HttpMethod.Post, Url);
            request.Content = new StringContent(body, Encoding.UTF8, "application/json");
            request.Headers.Add("X-Goog-Api-Key", apiKey);
            request.Headers.Add("X-Goog-FieldMask", "suggestions.placePrediction.text.text");

            using var response = await _http.SendAsync(request);
            if (!response.IsSuccessStatusCode)
            {
                _logger.Warning("Place suggestion request failed with status code {StatusCode}.", (int) response.StatusCode);
                return Array.Empty<string>();
            }

            var json = await response.Content.ReadAsStringAsync();
            var result = JsonConvert.DeserializeObject<AutocompleteResponse>(json);

            return result?.Suggestions?
                         .Select(x => x?.PlacePrediction?.Text?.Text)
                         .Where(x => !string.IsNullOrEmpty(x))
                         .ToList()
                   ?? (IReadOnlyList<string>) Array.Empty<string>();
        }
        catch (Exception ex)
        {
            // timeouts, network and parsing errors must never break the editor
            _logger.Warning(ex, "Place suggestion request failed.");
            return Array.Empty<string>();
        }
    }

    #region Response DTOs

    private class AutocompleteResponse
    {
        public List<Suggestion> Suggestions { get; set; }
    }

    private class Suggestion
    {
        public PlacePrediction PlacePrediction { get; set; }
    }

    private class PlacePrediction
    {
        public FormattableText Text { get; set; }
    }

    private class FormattableText
    {
        public string Text { get; set; }
    }

    #endregion
}

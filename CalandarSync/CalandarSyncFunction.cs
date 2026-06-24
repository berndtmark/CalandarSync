using CalandarSync.Secrets;
using Ical.Net;
using Ical.Net.Serialization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;
using System.Text.Json;

namespace CalandarSync;

public class CalendarConfig
{
    public string Url { get; set; } = string.Empty;
    public List<string> Exclude { get; set; } = [];
}

public class CalandarSyncFunction(ILogger<CalandarSyncFunction> logger, IMemoryCache cache, ISecretsManager secretsManager, IHttpClientFactory httpClientFactory)
{
    private const string CacheKey = "CalendarConfigCache";

    [Function("CalandarSync")]
    public async Task <IActionResult> Run([HttpTrigger(AuthorizationLevel.Function, "get", "post")] HttpRequest req)
    {
        logger.LogInformation("Processing calendar filter request.");

        try
        {
            var configs = await GetCalendarConfigsAsync();
            if (configs == null || !configs.Any())
            {
                return new ObjectResult("No calendar configurations found.") { StatusCode = 500 };
            }

            var filteredIcs = await ProcessCalendarsAsync(configs);
            if (string.IsNullOrEmpty(filteredIcs))
            {
                return new ObjectResult("Failed to generate the combined calendar.") { StatusCode = 500 };
            }

            logger.LogInformation("Processing calendar filter request Succeeded.");
            return new FileContentResult(System.Text.Encoding.UTF8.GetBytes(filteredIcs), "text/calendar")
            {
                FileDownloadName = "combined_filtered_calendar.ics"
            };
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "An unexpected error occurred.");
            return new ObjectResult("An error occurred while processing your request.") { StatusCode = 500 };
        }
    }

    private async Task<List<CalendarConfig>?> GetCalendarConfigsAsync()
    {
        var secretJson = await cache.GetOrCreateAsync(CacheKey, async entry =>
        {
            logger.LogInformation("Cache miss. Fetching calendar config dynamically from Bitwarden...");
            entry.AbsoluteExpirationRelativeToNow = TimeSpan.FromHours(1);
            return await secretsManager.GetSecretValueAsync(Secret.Calandars);
        });

        if (string.IsNullOrEmpty(secretJson))
        {
            logger.LogWarning("No secret found in cache or from Bitwarden.");
            return null;
        }

        try
        {
            return JsonSerializer.Deserialize<List<CalendarConfig>>(secretJson);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Failed to parse calendar configurations from secret.");
            throw;
        }
    }

    private async Task<string?> ProcessCalendarsAsync(List<CalendarConfig> configs)
    {
        var combinedCalendar = new Calendar();
        using var httpClient = httpClientFactory.CreateClient();

        foreach (var config in configs)
        {
            if (string.IsNullOrEmpty(config.Url)) continue;

            try
            {
                var icalData = await httpClient.GetStringAsync(config.Url);
                var calendar = Calendar.Load(icalData);

                if (calendar == null)
                {
                    logger.LogWarning($"Could not parse calendar from URL: {config.Url}");
                    continue;
                }

                foreach (var ev in calendar.Events)
                {
                    var summary = ev.Summary ?? string.Empty;
                    if (!config.Exclude.Any(e => summary.Contains(e, StringComparison.OrdinalIgnoreCase)))
                    {
                        combinedCalendar.Events.Add(ev);
                    }
                }
            }
            catch (Exception ex)
            {
                logger.LogError(ex, $"Error processing calendar from URL: {config.Url}");
                // Continue processing other calendars
            }
        }

        var serializer = new CalendarSerializer();
        return serializer.SerializeToString(combinedCalendar);
    }
}
using AtmosTrack.Core.Services;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Extensions.Logging;

namespace AtmosTrack.Worker;

/// <summary>
/// Timer-triggered collection of observations, forecasts and alerts for every saved location.
/// The schedule is the app setting <c>CollectionSchedule</c> (NCRONTAB, six fields); default every 30 minutes.
/// </summary>
public sealed class CollectWeatherFunction(IWeatherCollectionJob job, ILogger<CollectWeatherFunction> logger)
{
    [Function("CollectWeather")]
    public async Task Run([TimerTrigger("%CollectionSchedule%")] TimerInfo timer, CancellationToken cancellationToken)
    {
        if (timer.IsPastDue) logger.LogWarning("Collection timer is running late.");

        var summary = await job.RunAsync(cancellationToken);

        // Surface partial failure to the host so it shows up as a failed invocation in Application Insights.
        if (summary.Failed > 0)
            throw new InvalidOperationException($"{summary.Failed} of {summary.Locations} locations failed to collect.");
    }
}

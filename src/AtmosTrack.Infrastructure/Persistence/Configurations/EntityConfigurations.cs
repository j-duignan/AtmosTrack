using AtmosTrack.Core.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AtmosTrack.Infrastructure.Persistence.Configurations;

internal sealed class LocationConfiguration : IEntityTypeConfiguration<Location>
{
    public void Configure(EntityTypeBuilder<Location> b)
    {
        b.Property(x => x.UserId).HasMaxLength(450).IsRequired();
        b.Property(x => x.Name).HasMaxLength(200).IsRequired();
        b.Property(x => x.Country).HasMaxLength(100);
        b.Property(x => x.Region).HasMaxLength(100);
        b.Property(x => x.Timezone).HasMaxLength(64);

        // Deleting a user removes their locations (and, by cascade, the data collected for them).
        b.HasOne<ApplicationUser>().WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Cascade);

        // A user cannot save the same place twice; also serves "list my locations" queries.
        b.HasIndex(x => new { x.UserId, x.Latitude, x.Longitude }).IsUnique();
    }
}

internal sealed class WeatherObservationConfiguration : IEntityTypeConfiguration<WeatherObservation>
{
    public void Configure(EntityTypeBuilder<WeatherObservation> b)
    {
        b.HasOne(x => x.Location).WithMany(l => l.Observations).HasForeignKey(x => x.LocationId).OnDelete(DeleteBehavior.Cascade);

        // Duplicate prevention + the access path for history/analytics (range scans by location and time).
        b.HasIndex(x => new { x.LocationId, x.ObservedAtUtc }).IsUnique();
    }
}

internal sealed class WeatherForecastConfiguration : IEntityTypeConfiguration<WeatherForecast>
{
    public void Configure(EntityTypeBuilder<WeatherForecast> b)
    {
        b.HasOne(x => x.Location).WithMany(l => l.Forecasts).HasForeignKey(x => x.LocationId).OnDelete(DeleteBehavior.Cascade);

        b.HasIndex(x => new { x.LocationId, x.IssuedAtUtc, x.TargetTimeUtc }).IsUnique();
        // Forecast-vs-observation accuracy joins on location + target time.
        b.HasIndex(x => new { x.LocationId, x.TargetTimeUtc });
    }
}

internal sealed class WeatherAlertConfiguration : IEntityTypeConfiguration<WeatherAlert>
{
    public void Configure(EntityTypeBuilder<WeatherAlert> b)
    {
        b.HasOne(x => x.Location).WithMany(l => l.Alerts).HasForeignKey(x => x.LocationId).OnDelete(DeleteBehavior.Cascade);

        b.Property(x => x.Type).HasConversion<string>().HasMaxLength(32);
        b.Property(x => x.Severity).HasConversion<string>().HasMaxLength(16);
        b.Property(x => x.Title).HasMaxLength(200).IsRequired();
        b.Property(x => x.Message).HasMaxLength(1000).IsRequired();

        b.HasIndex(x => new { x.LocationId, x.Type, x.StartsUtc }).IsUnique();
        b.HasIndex(x => new { x.LocationId, x.ExpiresUtc });
    }
}

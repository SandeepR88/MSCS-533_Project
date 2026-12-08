using SQLite;

namespace LocationHeatMapApp.Models;

/// <summary>
/// One GPS sample saved locally in SQLite.
/// </summary>
[Table("LocationRecords")]
public class LocationRecord
{
    [PrimaryKey, AutoIncrement]
    public int Id { get; set; }

    [Indexed]
    public double Latitude { get; set; }

    public double Longitude { get; set; }

    /// <summary>Horizontal accuracy in meters, when supplied by the device.</summary>
    public double? AccuracyMeters { get; set; }

    /// <summary>UTC timestamp makes records consistent across time zones.</summary>
    [Indexed]
    public DateTime RecordedAtUtc { get; set; }
}

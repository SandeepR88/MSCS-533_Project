using LocationHeatMapApp.Models;
using LocationHeatMapApp.Services;
using Microsoft.Maui.Controls.Maps;
using Microsoft.Maui.Devices.Sensors;
using Microsoft.Maui.Maps;

namespace LocationHeatMapApp;

public partial class MainPage : ContentPage
{
    private readonly LocationDatabase _database;
    private readonly IGeolocation _geolocation = Geolocation.Default;
    private readonly List<Location> _route = [];
    private bool _isTracking;
    private bool _isBusy;
    private const int TrackingIntervalSeconds = 15;
    private const double HeatRadiusMeters = 65;

    public MainPage(LocationDatabase database)
    {
        InitializeComponent();
        _database = database;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await RefreshMapAsync();
    }

    private async void OnTrackButtonClicked(object sender, EventArgs e)
    {
        if (_isTracking)
        {
            _isTracking = false;
            TrackButton.Text = "Start Tracking";
            StatusLabel.Text = "Tracking paused.";
            return;
        }

        var permission = await EnsureLocationPermissionAsync();
        if (!permission)
            return;

        _isTracking = true;
        TrackButton.Text = "Stop Tracking";
        StatusLabel.Text = "Tracking active. A point is saved every 15 seconds.";

        // Save a point immediately, then continue at a measured interval.
        await CaptureAndSaveLocationAsync();

        Dispatcher.StartTimer(TimeSpan.FromSeconds(TrackingIntervalSeconds), () =>
        {
            if (!_isTracking)
                return false;

            _ = CaptureAndSaveLocationAsync();
            return true;
        });
    }

    private async void OnMyLocationClicked(object sender, EventArgs e)
    {
        if (_isBusy)
            return;

        try
        {
            if (!await EnsureLocationPermissionAsync())
                return;

            var location = await GetCurrentLocationAsync();
            if (location is null)
            {
                StatusLabel.Text = "Location unavailable. Check GPS and try again.";
                return;
            }

            LocationMap.MoveToRegion(MapSpan.FromCenterAndRadius(
                location, Distance.FromMeters(500)));
            StatusLabel.Text = $"Current location: {location.Latitude:F5}, {location.Longitude:F5}";
        }
        catch (Exception ex)
        {
            await DisplayAlert("Location error", ex.Message, "OK");
        }
    }

    private async void OnClearHistoryClicked(object sender, EventArgs e)
    {
        var confirmed = await DisplayAlert(
            "Clear saved history",
            "Delete all locally stored location points?",
            "Delete", "Cancel");

        if (!confirmed)
            return;

        await _database.ClearAsync();
        _route.Clear();
        await RefreshMapAsync();
        StatusLabel.Text = "Location history cleared.";
    }

    private async Task<bool> EnsureLocationPermissionAsync()
    {
        var status = await Permissions.CheckStatusAsync<Permissions.LocationWhenInUse>();
        if (status != PermissionStatus.Granted)
            status = await Permissions.RequestAsync<Permissions.LocationWhenInUse>();

        if (status == PermissionStatus.Granted)
            return true;

        await DisplayAlert(
            "Location permission required",
            "Allow location access while using the app to record your route.",
            "OK");
        return false;
    }

    private async Task<Location?> GetCurrentLocationAsync()
    {
        var request = new GeolocationRequest(
            GeolocationAccuracy.Best,
            TimeSpan.FromSeconds(12));

        return await _geolocation.GetLocationAsync(request);
    }

    private async Task CaptureAndSaveLocationAsync()
    {
        if (_isBusy)
            return;

        _isBusy = true;
        try
        {
            var location = await GetCurrentLocationAsync();
            if (location is null)
            {
                StatusLabel.Text = "GPS did not return a location. Retrying at next interval.";
                return;
            }

            var record = new LocationRecord
            {
                Latitude = location.Latitude,
                Longitude = location.Longitude,
                AccuracyMeters = location.Accuracy,
                RecordedAtUtc = DateTime.UtcNow
            };

            await _database.SaveAsync(record);
            _route.Add(new Location(location.Latitude, location.Longitude));
            AddHeatPoint(location);
            RedrawRoute();
            LocationMap.MoveToRegion(MapSpan.FromCenterAndRadius(
                location, Distance.FromMeters(500)));

            var count = await _database.GetCountAsync();
            CountLabel.Text = $"Saved points: {count}";
            StatusLabel.Text = $"Saved at {DateTime.Now:T} (accuracy: " +
                               $"{location.Accuracy?.ToString("F0") ?? "unknown"} m)";
        }
        catch (FeatureNotSupportedException)
        {
            StatusLabel.Text = "This device does not support geolocation.";
        }
        catch (FeatureNotEnabledException)
        {
            StatusLabel.Text = "Turn on device location services and try again.";
        }
        catch (PermissionException)
        {
            StatusLabel.Text = "Location permission was not granted.";
        }
        catch (Exception ex)
        {
            StatusLabel.Text = $"Could not save location: {ex.Message}";
        }
        finally
        {
            _isBusy = false;
        }
    }

    private async Task RefreshMapAsync()
    {
        try
        {
            var records = await _database.GetAllAsync();
            _route.Clear();
            LocationMap.MapElements.Clear();
            LocationMap.Pins.Clear();

            foreach (var record in records)
            {
                var location = new Location(record.Latitude, record.Longitude);
                _route.Add(location);
                AddHeatPoint(location);
            }

            RedrawRoute();
            CountLabel.Text = $"Saved points: {records.Count}";

            if (records.Count > 0)
            {
                var last = records[^1];
                var latest = new Location(last.Latitude, last.Longitude);
                LocationMap.MoveToRegion(MapSpan.FromCenterAndRadius(
                    latest, Distance.FromMeters(700)));
                LocationMap.Pins.Add(new Pin
                {
                    Label = "Latest saved location",
                    Location = latest,
                    Type = PinType.Place
                });
            }
            else
            {
                // Default map view until the first GPS sample is recorded.
                LocationMap.MoveToRegion(MapSpan.FromCenterAndRadius(
                    new Location(42.3601, -71.0589), Distance.FromKilometers(8)));
            }
        }
        catch (Exception ex)
        {
            StatusLabel.Text = $"Could not load saved locations: {ex.Message}";
        }
    }

    /// <summary>
    /// Draws translucent circles. This is a lightweight heat-map-style layer:
    /// overlapping circles make frequently visited areas visually stronger.
    /// It is not a kernel-density raster heatmap.
    /// </summary>
    private void AddHeatPoint(Location location)
    {
        var circle = new Circle
        {
            Center = location,
            Radius = Distance.FromMeters(HeatRadiusMeters),
            StrokeColor = Color.FromArgb("#AAE53935"),
            StrokeWidth = 1,
            FillColor = Color.FromArgb("#55E53935")
        };

        LocationMap.MapElements.Add(circle);
    }

    private void RedrawRoute()
    {
        // Rebuild only the route line; keep the heat circles already on the map.
        var existingLines = LocationMap.MapElements
            .OfType<Polyline>()
            .ToList();

        foreach (var line in existingLines)
            LocationMap.MapElements.Remove(line);

        if (_route.Count < 2)
            return;

        var polyline = new Polyline
        {
            StrokeColor = Color.FromArgb("#D32F2F"),
            StrokeWidth = 5
        };

        foreach (var point in _route)
            polyline.Geopath.Add(point);

        LocationMap.MapElements.Add(polyline);
    }
}

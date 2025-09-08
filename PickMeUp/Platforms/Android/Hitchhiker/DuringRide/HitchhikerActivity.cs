using System.Text.Json;
using Android;
using Android.App;
using Android.Content;
using Android.Content.PM;
using Android.Gms.Location;
using Android.Gms.Maps;
using Android.Gms.Maps.Model;
using Android.OS;
using Android.Util;
using Android.Views;
using Android.Widget;
using AndroidX.Core.App;
using AndroidX.Core.Content;
using Microsoft.AspNetCore.SignalR.Client;
using PickMeUp.Platforms.Android.Hitchhiker.AfterRide;
using PickMeUp.Platforms.Android.Map;
using PickMeUp.Platforms.Android.Menu;
using PickMeUp.Platforms.Android.Net;
using PickMeUp.Platforms.Android.RoleSelection;
using PickMeUp.Shared.DTO;
using PickMeUp.Shared.Storage;
using AButton = Android.Widget.Button;

namespace PickMeUp.Platforms.Android.Hitchhiker
{
    [Activity(Label = "Hitchhiker", MainLauncher = false, Theme = "@style/MainTheme",
        ConfigurationChanges = ConfigChanges.ScreenSize | ConfigChanges.Orientation)]
    public class HitchhikerActivity : BaseMenuActivity, IOnMapReadyCallback
    {
        // ============ Constants ============
        private const int RequestLocationPerm = 1001;
        private readonly string BaseUrl = UriClient.BaseUrl;

        // ============ Map / UI ============
        private MapView? _mapView;
        private GoogleMap? _googleMap;

        private Marker? _driverMarker;
        private Marker? _hitchhikerMarker;
        private Polyline? _driverRoutePolyline;

        private AButton? _helpButton;
        private AButton? _centerDriverButton;
        private AButton? _endRideButton;

        // ============ Realtime / Location ============
        private HubConnection? _hubConnection;
        private IFusedLocationProviderClient? _fused;
        private LocationCallback? _locationCallback;

        // ============ State ============
        private readonly List<LatLng> _routePoints = new();
        private int _driveId = -1;
        private int _driverId = -1;

        private IDisposable? _driverCancelledSub;
        private bool _cancelHandled;

        // ===========================================
        // Lifecycle
        // ===========================================
        protected override async void OnCreate(Bundle? savedInstanceState)
        {
            base.OnCreate(savedInstanceState);

            // Intent
            _driveId = Intent.GetIntExtra("driveId", -1);
            _driverId = Intent.GetIntExtra("driverId", -1);

            SetContentView(Resource.Layout.hitchhiker_map_layout);

            InitializeUI();
            SetupMap(savedInstanceState);
            SetupButtons();

            // Location client & callback
            _fused = LocationServices.GetFusedLocationProviderClient(this);
            _locationCallback = new MyLocationCallback(this);

            if (_driveId > 0)
            {
                await ConnectToSignalRAsync(_driveId);
                _ = LoadAndShowDriverRouteAsync(); // non-blocking
            }
        }

        protected override void OnStart()
        {
            base.OnStart();
            _mapView?.OnStart();
        }

        protected override void OnResume()
        {
            base.OnResume();
            _mapView?.OnResume();
        }

        protected override async void OnPause()
        {
            base.OnPause();
            _mapView?.OnPause();
            if (_fused != null && _locationCallback != null)
            {
                try { await _fused.RemoveLocationUpdatesAsync(_locationCallback); } catch { }
            }
        }

        protected override void OnStop()
        {
            _mapView?.OnStop();
            base.OnStop();
        }

        protected override void OnDestroy()
        {
            try
            {
                // 1) MapView lifecycle
                _mapView?.OnDestroy();

                // 2) Stop SignalR (fire-and-forget; don't block OnDestroy)
                var hub = _hubConnection;
                _hubConnection = null;
                if (hub != null)
                {
                    _ = Task.Run(async () =>
                    {
                        try { await hub.StopAsync(); } catch { }
                        try { await hub.DisposeAsync(); } catch { }
                    });
                }

                // 3) Stop location updates
                var fused = _fused;
                var cb = _locationCallback;
                _fused = null;
                _locationCallback = null;
                if (fused != null && cb != null)
                {
                    try { fused.RemoveLocationUpdatesAsync(cb); } catch { /* swallow */ }
                }
            }
            finally
            {
                // 4) GUARANTEE super is called
                base.OnDestroy();
            }
        }

        public override void OnLowMemory() => _mapView?.OnLowMemory();

        public override void OnBackPressed()
        {
            new AndroidX.AppCompat.App.AlertDialog.Builder(this)
                .SetTitle("Leave ride?")
                .SetMessage("Are you sure you want to leave this ride and return to role selection?")
                .SetPositiveButton("Yes", async (s, e) =>
                {
                    try { await CancelRideAndExitAsync(); }
                    catch (Exception ex) { Toast.MakeText(this, "Cancel error: " + ex.Message, ToastLength.Long).Show(); }
                })
                .SetNegativeButton("No", (s, e) => { })
                .Show();
        }

        // ===========================================
        // Initialization
        // ===========================================
        private void InitializeUI()
        {
            _mapView = FindViewById<MapView>(Resource.Id.mapView);
            _helpButton = FindViewById<AButton>(Resource.Id.helpButton);
            _centerDriverButton = FindViewById<AButton>(Resource.Id.centerDriverButton);
            _endRideButton = FindViewById<AButton>(Resource.Id.endRideButton);

            _helpButton!.Click += (s, e) =>
            {
                new AndroidX.AppCompat.App.AlertDialog.Builder(this)
                    .SetTitle("Emergency")
                    .SetMessage("Do you need help?")
                    .SetPositiveButton("Yes", (sender, args) =>
                        Toast.MakeText(this, "🚨 Help is on the way", ToastLength.Long).Show())
                    .SetNegativeButton("No", (sender, args) => { })
                    .Show();
            };
        }

        private void SetupMap(Bundle? savedInstanceState)
        {
            _mapView?.OnCreate(savedInstanceState);
            _mapView?.GetMapAsync(this);
        }

        private void SetupButtons()
        {
            _centerDriverButton!.Click += (s, e) =>
            {
                if (_driverMarker != null)
                    _googleMap?.AnimateCamera(CameraUpdateFactory.NewLatLngZoom(_driverMarker.Position, 17));
                else
                    Toast.MakeText(this, "No driver location yet", ToastLength.Short).Show();
            };

            // 🔧 CHANGED: End Ride now always cleans up & goes to rating (no gate)
            _endRideButton!.Click += async (s, e) =>
            {
                if (_driveId <= 0)
                {
                    Toast.MakeText(this, "Drive not found.", ToastLength.Long).Show();
                    return;
                }

                string? driverName = Intent.GetStringExtra("driverName");
                await EndRideAndGoToRatingAsync(_driverId, _driveId, driverName);
            };
        }

        // ===========================================
        // Permissions & Map Ready
        // ===========================================
        public async void OnMapReady(GoogleMap googleMap)
        {
            _googleMap = googleMap;
            _googleMap.UiSettings.ZoomControlsEnabled = true;
            _googleMap.UiSettings.MyLocationButtonEnabled = true;

            if (!await EnsureLocationPermissionAsync()) return;
            await InitAfterLocationPermissionAsync();
        }

        private async Task<bool> EnsureLocationPermissionAsync()
        {
            if (ContextCompat.CheckSelfPermission(this, Manifest.Permission.AccessFineLocation) == Permission.Granted)
                return true;

            ActivityCompat.RequestPermissions(this, new[] { Manifest.Permission.AccessFineLocation }, RequestLocationPerm);
            return false;
        }

        public override void OnRequestPermissionsResult(int requestCode, string[] permissions, Permission[] grantResults)
        {
            base.OnRequestPermissionsResult(requestCode, permissions, grantResults);
            if (requestCode == RequestLocationPerm &&
                grantResults.Length > 0 && grantResults[0] == Permission.Granted)
            {
                _ = InitAfterLocationPermissionAsync();
            }
            else
            {
                Toast.MakeText(this, "Location permission is required to show your position.", ToastLength.Long).Show();
            }
        }

        private async Task InitAfterLocationPermissionAsync()
        {
            EnableMyLocationIfPermitted();
            StartLocationUpdates();

            // If points were fetched before map ready, draw; else fetch
            if (_routePoints.Count > 1 && _googleMap != null)
                DrawRoute(_routePoints);
            else if (_driveId > 0)
                await LoadAndShowDriverRouteAsync();
        }

        private void EnableMyLocationIfPermitted()
        {
            if (_googleMap == null) return;
            if (ContextCompat.CheckSelfPermission(this, Manifest.Permission.AccessFineLocation) == Permission.Granted)
            {
                try { _googleMap.MyLocationEnabled = true; } catch { }
            }
        }

        private async void StartLocationUpdates()
        {
            if (_fused == null) return;
            try
            {
                var request = LocationRequest.Create()
                    .SetPriority(LocationRequest.PriorityHighAccuracy)
                    .SetInterval(1000)
                    .SetFastestInterval(500);

                await _fused.RequestLocationUpdatesAsync(request, _locationCallback!, Looper.MainLooper);
            }
            catch (Java.Lang.SecurityException)
            {
                Toast.MakeText(this, "Location permission not granted.", ToastLength.Long).Show();
            }
            catch (Exception ex)
            {
                Toast.MakeText(this, $"Location error: {ex.Message}", ToastLength.Long).Show();
            }
        }

        // ===========================================
        // Realtime (SignalR)
        // ===========================================
        private async Task ConnectToSignalRAsync(int driveId)
        {
            _hubConnection = new HubConnectionBuilder()
                .WithUrl(BaseUrl + "hubs/ride")
                .WithAutomaticReconnect()
                .Build();

            // 🔧 CHANGED: Cleanup before navigation on remote no-show
            _hubConnection.On<int>("MarkedNoShowByDriver", async msgDriveId =>
            {
                RunOnUiThread(async () =>
                {
                    Toast.MakeText(this, "Driver marked you as no-show.", ToastLength.Long).Show();
                    try { await CleanupAfterRideAsync(); } catch { }
                    NavigateToRoleSelection();
                });
            });

            _driverCancelledSub = _hubConnection.On<int>("DriverCancelledDrive", msgDriveId =>
            {
                if (_cancelHandled || msgDriveId != _driveId) return;
                _cancelHandled = true;

                RunOnUiThread(async () =>
                {
                    try
                    {
                        Toast.MakeText(this, "The driver cancelled the ride.", ToastLength.Long).Show();

                        // Best-effort: leave group if still connected
                        try
                        {
                            if (_hubConnection?.State == HubConnectionState.Connected && _driveId > 0)
                                await _hubConnection.InvokeAsync("LeaveDriveGroup", _driveId);
                        }
                        catch (Exception ex)
                        {
                            Log.Warn("Hitchhiker", $"LeaveDriveGroup failed: {ex}");
                        }

                        await CleanupAfterRideAsync();       // stop timers, tracking, etc.
                        NavigateToRoleSelection();           // UI thread ok
                    }
                    catch (Exception ex)
                    {
                        Log.Error("Hitchhiker", $"Cancel handler error: {ex}");
                        try { NavigateToRoleSelection(); } catch { /* swallow */ }
                    }
                    finally
                    {
                        _driverCancelledSub?.Dispose();
                        _driverCancelledSub = null;
                    }
                });
            });

            _hubConnection.On<double, double>("DriverLocationUpdated", (lat, lng) =>
            {
                RunOnUiThread(() => UpdateDriverMarker(lat, lng));
            });

            await _hubConnection.StartAsync();
            await _hubConnection.InvokeAsync("JoinDriveGroup", driveId);

            _hubConnection.Reconnected += async _ =>
            {
                try { await _hubConnection.InvokeAsync("JoinDriveGroup", driveId); } catch { }
            };
        }

        // ===========================================
        // Route: Fetch + Draw
        // ===========================================
        private async Task LoadAndShowDriverRouteAsync()
        {
            if (_driveId <= 0) return;

            // Try inline polyline passed via Intent first
            var inline = Intent.GetStringExtra("encodedPolyline");
            if (!string.IsNullOrWhiteSpace(inline))
            {
                var ptsInline = MapService.DecodePolyline(inline) ?? new List<LatLng>();
                if (ptsInline.Count > 1)
                {
                    _routePoints.Clear();
                    _routePoints.AddRange(ptsInline);
                    if (_googleMap != null) DrawRoute(_routePoints);
                    return;
                }
            }

            // Fallback: GET from backend
            var fetched = await FetchRoutePointsAsync(_driveId);
            _routePoints.Clear();
            _routePoints.AddRange(fetched);

            if (_googleMap != null && _routePoints.Count > 1)
                DrawRoute(_routePoints);
        }

        private async Task<List<LatLng>> FetchRoutePointsAsync(int driveId)
        {
            try
            {
                using var http = new HttpClient { BaseAddress = new Uri(BaseUrl) };
                var res = await http.GetAsync($"api/drives/{driveId}");
                var body = await res.Content.ReadAsStringAsync();

                if (!res.IsSuccessStatusCode)
                {
                    var code = (int)res.StatusCode;
                    RunOnUiThread(() => Toast.MakeText(this, $"Route fetch failed ({code})", ToastLength.Long).Show());
                    return new List<LatLng>();
                }

                using var doc = JsonDocument.Parse(body);
                string? encoded = null;

                // Root
                if (doc.RootElement.TryGetProperty("encodedPolyline", out var ep))
                    encoded = ep.GetString();
                else if (doc.RootElement.TryGetProperty("EncodedPolyline", out ep))
                    encoded = ep.GetString();
                else
                {
                    // Common nesting
                    if (doc.RootElement.TryGetProperty("route", out var route))
                    {
                        if (route.TryGetProperty("encodedPolyline", out var nep))
                            encoded = nep.GetString();
                        else if (route.TryGetProperty("EncodedPolyline", out nep))
                            encoded = nep.GetString();
                    }
                }

                if (string.IsNullOrWhiteSpace(encoded))
                {
                    RunOnUiThread(() => Toast.MakeText(this, "No encoded polyline in response.", ToastLength.Long).Show());
                    return new List<LatLng>();
                }

                var pts = MapService.DecodePolyline(encoded) ?? new List<LatLng>();
                if (pts.Count < 2)
                    RunOnUiThread(() => Toast.MakeText(this, "Polyline decoded to < 2 points.", ToastLength.Long).Show());

                return pts;
            }
            catch (Exception ex)
            {
                RunOnUiThread(() => Toast.MakeText(this, "Route error: " + ex.Message, ToastLength.Long).Show());
                return new List<LatLng>();
            }
        }

        private void DrawRoute(List<LatLng> pts)
        {
            if (_googleMap == null || pts.Count < 2) return;

            RunOnUiThread(() =>
            {
                _driverRoutePolyline?.Remove();

                var opts = new PolylineOptions()
                    .Add(pts.ToArray())
                    .InvokeWidth(12f)
                    .InvokeColor(global::Android.Graphics.Color.Rgb(33, 150, 243))
                    .Geodesic(true)
                    .InvokeZIndex(2f);

                _driverRoutePolyline = _googleMap.AddPolyline(opts);

                _googleMap.SetOnMapLoadedCallback(new MapLoadedCallback(() =>
                {
                    try
                    {
                        var builder = new LatLngBounds.Builder();
                        foreach (var p in pts) builder.Include(p);
                        var bounds = builder.Build();
                        _googleMap.AnimateCamera(CameraUpdateFactory.NewLatLngBounds(bounds, 80));
                    }
                    catch { /* ignore bounds errors */ }
                }));

            });
        }

        private void UpdateDriverMarker(double lat, double lng)
        {
            var driverLocation = new LatLng(lat, lng);

            if (_driverMarker == null)
            {
                var markerOptions = new MarkerOptions()
                    .SetPosition(driverLocation)
                    .SetTitle("Driver")
                    .SetIcon(BitmapDescriptorFactory.DefaultMarker(BitmapDescriptorFactory.HueBlue));

                _driverMarker = _googleMap?.AddMarker(markerOptions);
                _googleMap?.MoveCamera(CameraUpdateFactory.NewLatLngZoom(driverLocation, 17));
            }
            else
            {
                _driverMarker.Position = driverLocation;
            }
        }

        // ===========================================
        // Menus (Show/No-Show + Cancel)
        // ===========================================
        protected override void CustomizeMenu(IMenu menu)
        {
            menu.FindItem(Resource.Id.menu_show_no_show)?.SetVisible(true);
            menu.FindItem(Resource.Id.menu_cancel_drive)?.SetVisible(true);
        }

        protected override bool HandleCustomMenuItem(IMenuItem item)
        {
            if (item.ItemId == Resource.Id.menu_show_no_show)
            {
                if (_driveId <= 0 || _driverId <= 0)
                {
                    Toast.MakeText(this, "Ride context missing.", ToastLength.Short).Show();
                    return true;
                }
                ShowArrivalDialog(_driverId, _driveId);
                return true;
            }

            if (item.ItemId == Resource.Id.menu_cancel_drive)
            {
                new AndroidX.AppCompat.App.AlertDialog.Builder(this)
                    .SetTitle("Cancel ride?")
                    .SetMessage("Are you sure you want to cancel this ride?")
                    .SetPositiveButton("Yes", async (s, e) =>
                    {
                        try { await CancelRideAndExitAsync(); }
                        catch (Exception ex) { Toast.MakeText(this, "Cancel error: " + ex.Message, ToastLength.Long).Show(); }
                    })
                    .SetNegativeButton("No", (s2, e2) => { })
                    .Show();

                return true;
            }

            return false;
        }

        private async void ShowArrivalDialog(int driverId, int driveId)
        {
            var dlg = new AndroidX.AppCompat.App.AlertDialog.Builder(this);
            dlg.SetTitle("Did the driver arrive?");
            dlg.SetMessage("Please confirm the driver’s arrival.");

            dlg.SetPositiveButton("Yes", async (_, __) =>
            {
                try
                {
                    var prefs = GetSharedPreferences("pickmeup", FileCreationMode.Private);
                    prefs.Edit().PutBoolean($"hitch_shown_{driveId}", true).Apply();

                    var toll = await GetDriveTollAsync(driveId);
                    if (toll > 0) Toast.MakeText(this, $"Paid ₪{toll:0.##}", ToastLength.Long).Show();
                    else Toast.MakeText(this, "Confirmed. No payment required.", ToastLength.Short).Show();

                    await NotifyPaidAsync(driverId, driveId);
                }
                catch (Exception ex)
                {
                    global::Android.Util.Log.Error("Hitch", "Show/No-Show YES failed: " + ex);
                    Toast.MakeText(this, "Error: " + ex.Message, ToastLength.Long).Show();
                }
            });

            // 🔧 CHANGED: “No” = strike + same as End Ride (cleanup → rating)
            dlg.SetNegativeButton("No", async (_, __) =>
            {
                try
                {
                    await ReportDriverNoShowAsync(driverId, driveId);
                    string? driverName = Intent.GetStringExtra("driverName");
                    await EndRideAndGoToRatingAsync(driverId, driveId, driverName);
                }
                catch (Exception ex)
                {
                    global::Android.Util.Log.Error("Hitch", "Show/No-Show NO failed: " + ex);
                    Toast.MakeText(this, "Error: " + ex.Message, ToastLength.Long).Show();
                }
            });

            dlg.SetNeutralButton("Cancel", (_, __) => { });
            dlg.Show();
        }

        // ===========================================
        // Server helpers
        // ===========================================
        private async Task<decimal> GetDriveTollAsync(int driveId)
        {
            try
            {
                using var http = new HttpClient { BaseAddress = new Uri(BaseUrl) };
                var resp = await http.GetAsync($"api/drives/{driveId}");
                if (!resp.IsSuccessStatusCode) return 0;

                var json = await resp.Content.ReadAsStringAsync();
                var dto = JsonSerializer.Deserialize<DriveDto>(
                    json, new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
                return dto?.Toll ?? 0;
            }
            catch (Exception ex)
            {
                global::Android.Util.Log.Error("Hitch", "Toll fetch failed: " + ex);
                return 0;
            }
        }

        private async Task ReportDriverNoShowAsync(int driverId, int driveId)
        {
            var hitchIdStr = await Microsoft.Maui.Storage.SecureStorage.GetAsync("user_id");
            var hitchId = int.TryParse(hitchIdStr, out var v) ? v : -1;
            try { await _hubConnection?.InvokeAsync("ReportDriverNoShow", driverId, driveId, hitchId); } catch { }
        }

        private async Task NotifyPaidAsync(int driverId, int driveId)
        {
            try { await _hubConnection?.InvokeAsync("NotifyRidePaid", driverId, driveId); } catch { }
        }

        // ===========================================
        // Teardown & Navigation
        // ===========================================
        private async Task CleanupRealtimeAndLocationAsync()
        {
            try
            {
                if (_hubConnection != null)
                {
                    if (_hubConnection.State == HubConnectionState.Connected && _driveId > 0)
                    {
                        try { await _hubConnection.InvokeAsync("LeaveDriveGroup", _driveId); } catch { }
                    }

                    try { await _hubConnection.StopAsync(); } catch { }
                    try { await _hubConnection.DisposeAsync(); } catch { }
                    _hubConnection = null;
                }
            }
            catch { /* ignore */ }

            try
            {
                if (_fused != null && _locationCallback != null)
                    await _fused.RemoveLocationUpdatesAsync(_locationCallback);
            }
            catch { /* ignore */ }
        }

        private void CleanupMapUi()
        {
            RunOnUiThread(() =>
            {
                _driverRoutePolyline?.Remove(); _driverRoutePolyline = null;
                _driverMarker?.Remove(); _driverMarker = null;
                _hitchhikerMarker?.Remove(); _hitchhikerMarker = null;
                _routePoints.Clear();
            });
        }

        private void ResetLocalStateAndUi()
        {
            ActiveSession.Clear();
            if (_driveId > 0)
            {
                var prefs = GetSharedPreferences("pickmeup", FileCreationMode.Private);
                prefs.Edit().Remove($"hitch_shown_{_driveId}").Apply();
            }
            _driveId = -1;
            _driverId = -1;
        }

        private async Task CleanupAfterRideAsync()
        {
            await CleanupRealtimeAndLocationAsync();
            CleanupMapUi();
            ResetLocalStateAndUi();
        }

        private void NavigateToRoleSelection()
        {
            var intent = new Intent(this, typeof(RoleSelectionActivity));
            intent.SetFlags(ActivityFlags.ClearTop | ActivityFlags.NewTask | ActivityFlags.SingleTop);
            StartActivity(intent);
            Finish();
        }

        private async Task CancelRideAndExitAsync()
        {
            var myIdStr = await Microsoft.Maui.Storage.SecureStorage.GetAsync("user_id");
            var myId = int.TryParse(myIdStr, out var v) ? v : -1;
            var myName = await Microsoft.Maui.Storage.SecureStorage.GetAsync("full_name");

            if (_driverId > 0 && _driveId > 0 && myId > 0)
            {
                try { await _hubConnection?.InvokeAsync("HitchhikerCancelRide", _driverId, _driveId, myId, myName); } catch { }
            }

            await CleanupAfterRideAsync();
            NavigateToRoleSelection();
        }

        private async Task EndRideAndGoToRatingAsync(int driverId, int driveId, string? driverName)
        {
            // Stop realtime + GPS and clear the MAP ONLY — keep session for the rating screen
            await CleanupRealtimeAndLocationAsync();
            CleanupMapUi();

            // Keep session context for rating screen
            PickMeUp.Shared.Storage.ActiveSession.SaveHitchhiker(driveId, driverId);

            // Optional: persist rating context too
            var prefs = GetSharedPreferences("pickmeup", FileCreationMode.Private);
            prefs.Edit()
                .PutInt("pending_rating_drive_id", driveId)
                .PutInt("pending_rating_driver_id", driverId)
                .PutString("pending_rating_driver_name", driverName ?? "Driver")
                .PutBoolean("pending_rating_active", true)
                .Apply();

            // Launch rating
            var intent = new Intent(this, typeof(HitchhikerRateDriverActivity));
            intent.PutExtra("driveId", driveId);
            intent.PutExtra("driverId", driverId);
            intent.PutExtra("driverName", driverName ?? "Driver");
            StartActivity(intent);
            Finish();
        }

        // ===========================================
        // Location callback (inner class)
        // ===========================================
        private class MyLocationCallback : LocationCallback
        {
            private readonly HitchhikerActivity _activity;
            public MyLocationCallback(HitchhikerActivity act) => _activity = act;

            public override void OnLocationResult(LocationResult result)
            {
                var l = result.LastLocation;
                if (l == null) return;

                var current = new LatLng(l.Latitude, l.Longitude);

                _activity.RunOnUiThread(() =>
                {
                    if (_activity._hitchhikerMarker == null)
                    {
                        var markerOptions = new MarkerOptions()
                            .SetPosition(current)
                            .SetTitle("You")
                            .SetIcon(BitmapDescriptorFactory.DefaultMarker(BitmapDescriptorFactory.HueGreen));
                        _activity._hitchhikerMarker = _activity._googleMap?.AddMarker(markerOptions);
                    }
                    else
                    {
                        _activity._hitchhikerMarker.Position = current;
                    }
                });
            }
        }

        private sealed class MapLoadedCallback : global::Java.Lang.Object, GoogleMap.IOnMapLoadedCallback
        {
            private readonly Action _action;
            public MapLoadedCallback(Action action) => _action = action;
            public void OnMapLoaded() => _action();
        }
    }
}

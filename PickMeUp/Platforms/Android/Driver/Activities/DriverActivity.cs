using System.Net.Http.Headers;
using Android;
using Android.App;
using Android.Content;
using Android.Content.PM;
using Android.Gms.Maps;
using Android.Gms.Maps.Model;
using Android.Graphics;
using Android.OS;
using Android.Views;
using Android.Widget;
using AndroidX.Core.App;
using AndroidX.Core.Content;
using AndroidX.RecyclerView.Widget;
using PickMeUp.Platforms.Android.Api;
using PickMeUp.Platforms.Android.Driver.Adapters;
using PickMeUp.Platforms.Android.Driver.Interfaces;
using PickMeUp.Platforms.Android.Driver.Location;
using PickMeUp.Platforms.Android.Map;
using PickMeUp.Platforms.Android.Driver.Realtime;
using PickMeUp.Platforms.Android.Driver.Routing;
using PickMeUp.Platforms.Android.Driver.Utils;
using PickMeUp.Platforms.Android.Menu;
using PickMeUp.Platforms.Android.Net;
using PickMeUp.Platforms.Android.RoleSelection;
using PickMeUp.Shared.DTO;
using PickMeUp.Shared.Models;
using PickMeUp.Shared.Storage;
using AlertDialog = AndroidX.AppCompat.App.AlertDialog;
using Button = Android.Widget.Button;
using Orientation = Android.Widget.Orientation;

namespace PickMeUp.Platforms.Android.Driver.Activities
{
    [Activity(Label = "Driver", Theme = "@style/MainTheme", MainLauncher = false,
        ConfigurationChanges = ConfigChanges.ScreenSize | ConfigChanges.Orientation)]
    public class DriverActivity : BaseMenuActivity, IRouteManager, IOnMapReadyCallback
    {
        // UI
        private MapView? _mapView;
        private GoogleMap? _googleMap;
        private TextView? _etaTextView;
        private LinearLayout? _nextManeuverBar;
        private TextView? _maneuverText;
        private Button? _centerToggleButton;
        private Button? _helpButton;
        private Button? _startDriveButton;

        // Routing
        private LocationTracker? _locationTracker;
        private GoogleApi _googleApi;
        private IRouteUpdateStrategy _routeUpdateStrategy = new StaticTrim();

        // SignalR
        private IDriveRealtimeClient? _realtime;

        // State
        private bool _isFollowingUser = true;
        private string? _startAddress;
        private string? _destinationAddress;
        private long? _departureTimestamp;
        private LatLng? _lastKnownLocation;
        private readonly List<LatLng> _routePolylinePoints = new();
        private List<(string Instruction, LatLng StepLocation)> _instructions = new();
        private int _currentStepIndex = 0;
        private Polyline? _remainingRoutePolyline;
        private int _driveId;
        private DateTime _lastEtaUpdateTime = DateTime.MinValue;
        private LatLng? _lastUpdateLocation;
        private const double MovementThresholdMeters = 5;
        private bool _hasStartedRoute = false;
        private bool _isDriveStarted = false;

        // Ride requests
        private readonly Queue<RideReqDTO> _rideRequestQueue = new();
        private bool _isShowingRideRequest = false;
        private readonly List<PassengerOnRoute> _passengers = new();
        private AlertDialog? _passengerDialog;
        private HitchhikerStatusAdapter? _passengerAdapter;

        //Stops
        private const double StopClusterRadiusMeters = 25;
        private readonly List<StopCounter> _stopCounters = new();

        private const int RequestLocationId = 1001;
        private static readonly string[] _locationPermissions =
        {
             Manifest.Permission.AccessFineLocation,
             Manifest.Permission.AccessCoarseLocation
        };

        protected override async void OnCreate(Bundle? savedInstanceState)
        {
            base.OnCreate(savedInstanceState);
            //Reads the info that was passed from planning the drive
            _startAddress = Intent!.GetStringExtra("customStart");
            _departureTimestamp = Intent.GetLongExtra("departureTime", 0);
            _destinationAddress = Intent.GetStringExtra("destination");
            _driveId = Intent.GetIntExtra("driveId", -1);
            SetContentView(Resource.Layout.driver_map_layout);

            InitializeUI();
            SetupMap(savedInstanceState!);
            SetupButtons();

            _locationTracker = new LocationTracker(this, this);

            if (_driveId != -1)
            {
                // keep the session saved for the driver if he exits the app
                ActiveSession.SaveDriver(
                    _driveId,
                    _startAddress,
                    _destinationAddress,
                    _departureTimestamp > 0 ? _departureTimestamp : null
                );
                await ConnectToSignalRAsync(_driveId);
            }
        }

        private void InitializeUI()
        {
            _mapView = FindViewById<MapView>(Resource.Id.mapView);
            _etaTextView = FindViewById<TextView>(Resource.Id.etaTextView);
            _nextManeuverBar = FindViewById<LinearLayout>(Resource.Id.nextManeuverBar);
            _maneuverText = FindViewById<TextView>(Resource.Id.maneuverText);
            _centerToggleButton = FindViewById<Button>(Resource.Id.centerToggleButton);
            _helpButton = FindViewById<Button>(Resource.Id.helpButton);
            _startDriveButton = FindViewById<Button>(Resource.Id.startDriveButton);
        }

        private void SetupMap(Bundle savedInstanceState)
        {
            _mapView?.OnCreate(savedInstanceState);
            _mapView?.GetMapAsync(this);
        }

        private void SetupButtons()
        {
            _centerToggleButton!.Click += (s, e) =>
            {
                _isFollowingUser = !_isFollowingUser;
                _centerToggleButton.Text = _isFollowingUser ? "📍" : "🛑";

                if (_isFollowingUser && _lastKnownLocation != null)
                    UpdateCamera(_lastKnownLocation, _googleMap!.CameraPosition?.Bearing ?? 0f);
            };

            _startDriveButton!.Click += async (s, e) =>
            {
                if (!_isDriveStarted)
                {
                    _isDriveStarted = true;
                    _hasStartedRoute = true;
                    _startDriveButton.Text = "End Drive";
                    Toast.MakeText(this, "Drive started!", ToastLength.Short)!.Show();
                    _lastUpdateLocation = null; // ensure first trim isn't throttled
                    var _current = _lastKnownLocation ?? await _locationTracker!.GetLastKnownLocationAsync();
                    if (_current != null)
                        await RedrawRouteAsync(_current);
                    return;
                }

                // End drive flow
                var current = _lastUpdateLocation
              ?? _lastKnownLocation
              ?? await _locationTracker.GetLastKnownLocationAsync();

                if (current == null)
                {
                    Toast.MakeText(this, "Current location unavailable", ToastLength.Long)!.Show();
                    return;
                }


                var destCoords = await _googleApi.GeocodeAsync(_destinationAddress);
                if (destCoords == null)
                {
                    Toast.MakeText(this, "Destination location not found", ToastLength.Long)!.Show();
                    return;
                }
                //Driver can only end the drive if he is under 100 meters of the destination.
                double distance = SphericalUtil.ComputeDistanceBetween(
                    current, destCoords);

                if (distance <= 100)
                {
                    try
                    {
                        // same teardown as cancel
                        await CleanupAfterDriveAsync();
                    }
                    finally
                    {
                        // go to rating screen
                        var intent = new Intent(this, typeof(RatePassengersActivity));
                        intent.PutExtra("driveId", _driveId);
                        StartActivity(intent);
                        Finish();
                    }
                }
                else
                {
                    Toast.MakeText(this, $"Too far to end drive ({(int)distance}m away)", ToastLength.Long).Show();
                }
            };

            _helpButton.Click += (s, e) =>
            {
                new AlertDialog.Builder(this)
                    .SetTitle("Emergency")
                    .SetMessage("Do you need help?")
                    .SetPositiveButton("Yes", (sender, args) =>
                    {
                        Toast.MakeText(this, "🚨 Help is on the way", ToastLength.Long).Show();
                    })
                    .SetNegativeButton("No", (sender, args) => { })
                    .Show();
            };
        }

        public async void OnMapReady(GoogleMap googleMap)
        {
            _googleMap = googleMap;
            _googleMap.UiSettings.ZoomControlsEnabled = true;
            _googleMap.UiSettings.MyLocationButtonEnabled = true;

            // If permission isn't granted yet, we'll continue in OnRequestPermissionsResult
            if (!await EnsureLocationPermissionAsync())
                return;

            _googleApi = new GoogleApi();
            var token = await SecureStorage.GetAsync("auth_token");
            if (!string.IsNullOrWhiteSpace(token))
                UriClient.Client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

            // Permission already granted → do everything in one place
            await InitAfterLocationPermissionAsync();
        }


        private async Task InitAfterLocationPermissionAsync()
        {
            // Turn on the blue dot, etc.
            EnableMyLocationIfPermitted();

            // Start location tracking
            await _locationTracker.StartTrackingAsync();

            // Draw initial route and load instructions (same logic you had in OnMapReady)
            if (!string.IsNullOrWhiteSpace(_startAddress) && !string.IsNullOrWhiteSpace(_destinationAddress))
            {
                var start = await _googleApi.GeocodeAsync(_startAddress);
                if (start != null)
                {
                    await _googleApi.DrawRoute(
                        start.Latitude,
                        start.Longitude,
                        _destinationAddress,
                        GetDepartureTime(),
                        eta => _etaTextView.Text = $"ETA with traffic: {eta}",
                        points =>
                        {
                            _routePolylinePoints.Clear();
                            _routePolylinePoints.AddRange(points);

                            _remainingRoutePolyline ??= _googleMap.AddPolyline(new PolylineOptions()
                                .InvokeColor(global::Android.Graphics.Color.Blue)
                                .InvokeWidth(12));

                            _remainingRoutePolyline.Points = points; // full route initially
                        });

                    _lastKnownLocation = new LatLng(start.Latitude, start.Longitude);
                    await LoadNavigationInstructionsAsync(_lastKnownLocation);
                }
            }
        }


        public Task RedrawRouteAsync(LatLng currentLocation)
        {
            // Before the drive starts, keep the full line
            if (!_isDriveStarted)
            {
                RunOnUiThread(() =>
                {
                    if (_remainingRoutePolyline != null && _routePolylinePoints.Count > 0)
                        _remainingRoutePolyline.Points = _routePolylinePoints.ToList();
                });
                return Task.CompletedTask;
            }

            var remaining = _routeUpdateStrategy.UpdateRemaining(currentLocation, _routePolylinePoints);
            RunOnUiThread(() =>
            {
                if (_remainingRoutePolyline != null)
                    _remainingRoutePolyline.Points = remaining.ToList();
            });
            return Task.CompletedTask;
        }



        public async Task UpdateETAAsync(LatLng currentLocation)
        {
            _lastKnownLocation = currentLocation;
            if ((DateTime.Now - _lastEtaUpdateTime).TotalSeconds >= 10) //Update every 10 seconds
            {
                if (!string.IsNullOrEmpty(_destinationAddress))
                {
                    var eta = await _googleApi.UpdateEta(currentLocation, _destinationAddress);
                    RunOnUiThread(() => _etaTextView.Text = string.IsNullOrEmpty(eta) ? "ETA: --" : $"ETA: {eta}");
                }
                _lastEtaUpdateTime = DateTime.Now;
            }

            // Step advance
            if (_instructions.Count > 0 && _currentStepIndex < _instructions.Count - 1)
            {
                var nextStepPoint = _instructions[_currentStepIndex].StepLocation;
                double distance = SphericalUtil.ComputeDistanceBetween(currentLocation, nextStepPoint);

                if (distance < 30) //Switch step if under 30 meters from next step point
                {
                    _currentStepIndex++;
                    if (_currentStepIndex < _instructions.Count)
                    {
                        var next = _instructions[_currentStepIndex];
                        double nextDist = SphericalUtil.ComputeDistanceBetween(currentLocation, next.StepLocation);
                        _maneuverText.Text = $"In {(int)nextDist}m: {next.Instruction}";
                    }
                }
            }

            UpdateRouteProgress(currentLocation);

            if (_realtime != null)
            {
                await _realtime.UpdateDriverLocationAsync(
                    currentLocation.Latitude, currentLocation.Longitude, _driveId);
            }
        }


        private long GetDepartureTime() => new DateTimeOffset(DateTime.Now).ToUnixTimeSeconds();


        public async Task LoadNavigationInstructionsAsync(LatLng currentLocation)
        {
            _instructions = await _googleApi.GetNavigationInstructions(
                currentLocation.Latitude,
                currentLocation.Longitude,
                _destinationAddress,
                GetDepartureTime()
            );

            if (_instructions.Count > 0)
            {
                _currentStepIndex = 0;
                _maneuverText.Text = _instructions[_currentStepIndex].Instruction;
                _nextManeuverBar.Visibility = ViewStates.Visible;
            }
            else
            {
                _maneuverText.Text = "No directions found.";
            }
        }

        public void UpdateCamera(LatLng currentLocation, float bearing)
        {
            if (!_isFollowingUser) return;

            var cameraPosition = new CameraPosition.Builder()
                .Target(currentLocation)
                .Zoom(17f)
                .Bearing(bearing)
                .Tilt(45f)
                .Build();

            _googleMap.AnimateCamera(CameraUpdateFactory.NewCameraPosition(cameraPosition));
        }

        //Updates the polyline to show what the driver has completed and what he has left
        public void UpdateRouteProgress(LatLng currentLocation)
        {
            // Before the drive starts, always show the full route
            if (!_isDriveStarted)
            {
                if (_remainingRoutePolyline != null && _routePolylinePoints.Count > 0)
                {
                    RunOnUiThread(() =>
                        _remainingRoutePolyline.Points = _routePolylinePoints.ToList());
                }
                return;
            }

            // Throttle (optional)
            if (_lastUpdateLocation != null)
            {
                double moved = SphericalUtil.ComputeDistanceBetween(_lastUpdateLocation, currentLocation);
                if (moved < MovementThresholdMeters) return;
            }
            _lastUpdateLocation = currentLocation;

            if (_routePolylinePoints.Count > 1)
            {
                var remaining = _routeUpdateStrategy.UpdateRemaining(currentLocation, _routePolylinePoints);
                RunOnUiThread(() =>
                {
                    if (_remainingRoutePolyline != null)
                        _remainingRoutePolyline.Points = remaining.ToList();
                });
            }
        }


        //Cancels the drive and returns to role selection
        private async Task CancelDriveAndReturnAsync()
        {
            try
            {
                var driveService = new DrivesApi();

                var token = await SecureStorage.GetAsync("auth_token");
                if (!string.IsNullOrWhiteSpace(token))
                    driveService.SetBearerToken(token);

                // 1) Notify passengers (best-effort, do not block forever)
                try
                {
                    using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(2));
                    await _realtime.NotifyDriveCancelledAsync(_driveId);
                }
                catch (Exception ex)
                {
                    global::Android.Util.Log.Warn("Cancel", $"NotifyDriveCancelled failed: {ex}");
                    // continue; we still cancel and delete
                }

                // 2) Driver-side cleanup (stop updates, leave groups, clear UI, etc.)
                await CleanupAfterDriveAsync();

                // 3) Delete the drive server-side
                await driveService.DeleteAsync(_driveId);

                // 4) Navigate
                var intent = new Intent(this, typeof(RoleSelectionActivity));
                intent.SetFlags(ActivityFlags.ClearTop | ActivityFlags.NewTask);
                StartActivity(intent);
                Finish();
            }
            catch (ApiException ex)
            {
                Toast.MakeText(this, ex.Body ?? ex.Message, ToastLength.Long).Show();
            }
            catch (Exception ex)
            {
                Toast.MakeText(this, $"Error: {ex.Message}", ToastLength.Long).Show();
            }
        }


        //Cleans up all the saved data,hubs,maps, UI etc
        private async Task CleanupAfterDriveAsync()
        {
            // 1) Active storage / session
            try
            {
                ActiveSession.SaveDriver(-1, null, null, null);
            }
            catch { }

            // 2) Stop hub / realtime
            try
            {
                if (_realtime != null)
                {
                    await _realtime.StopAsync();
                    await _realtime.DisposeAsync();
                    _realtime = null;
                }
            }
            catch { }

            // 3) Stop background location
            try
            {
                _locationTracker = null;
            }
            catch { }

            // 4) Clear map polylines
            try
            {
                _remainingRoutePolyline?.Remove();
                _remainingRoutePolyline = null;

                foreach (var c in _stopCounters.ToList())
                {
                    try { c.Marker.Remove(); } catch { }
                    _stopCounters.Remove(c);
                }
                _routePolylinePoints.Clear();
                _instructions?.Clear();
                _currentStepIndex = 0;
            }
            catch { }

            // 5) Reset UI
            try
            {
                RunOnUiThread(() =>
                {
                    _etaTextView.Text = string.Empty;
                    _maneuverText.Text = string.Empty;
                    _startDriveButton.Text = "Start Drive";
                    _startDriveButton.Enabled = false;
                    _nextManeuverBar.Visibility = ViewStates.Gone;
                });
            }
            catch { }

            // 6) Clear any persisted keys if you used SharedPreferences for these
            try
            {
                var prefs = GetSharedPreferences("pickmeup", FileCreationMode.Private);
                using var e = prefs.Edit();
                e.Remove("drive_id");
                e.Remove("drive_departure_utc");
                e.Remove("drive_destination_json");
                e.Apply();
            }
            catch { }
        }


        protected override void OnResume() { base.OnResume(); _mapView?.OnResume(); }
        protected override void OnPause() { base.OnPause(); _mapView?.OnPause(); }
        protected override void OnStart() { base.OnStart(); _mapView?.OnStart(); }
        protected override void OnStop() { _mapView?.OnStop(); base.OnStop(); }
        protected override void OnDestroy() { base.OnDestroy(); _mapView?.OnDestroy(); }
        public override void OnLowMemory() => _mapView?.OnLowMemory();

        //Cancels the drive from the button in the menu
        private void CancelDrive()
        {
            if (!CanCancelDrive())
            {
                Toast.MakeText(this, "You cannot cancel less than 30 minutes before departure.", ToastLength.Long).Show();
                return;
            }
            new AlertDialog.Builder(this)
                .SetTitle("Cancel Drive")
                .SetMessage("Are you sure you want to cancel?")
                .SetPositiveButton("Yes", async (sender, args) =>
                {
                    await CancelDriveAndReturnAsync();
                })
                .SetNegativeButton("No", (sender, args) => { })
                .Show();
        }

        //Handles the back pressed button on the android
        public override void OnBackPressed()
        {
            CancelDrive();
        }

        //Checks that the driver isn't canceling the drive in under 30 mins before starting
        private bool CanCancelDrive()
        {
            if (!_departureTimestamp.HasValue)
                return true;
            long nowUnix = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            return _departureTimestamp.Value - nowUnix > 1800;
        }

        //Adds the extra buttons to the menu
        protected override void CustomizeMenu(IMenu menu)
        {
            menu.FindItem(Resource.Id.menu_show_no_show).SetVisible(true);
            menu.FindItem(Resource.Id.menu_cancel_drive).SetVisible(true);
        }

        //Implements them
        protected override bool HandleCustomMenuItem(IMenuItem item)
        {
            if (item.ItemId == Resource.Id.menu_show_no_show)
            {
                ShowPassengersDialog();
                return true;
            }
            else if (item.ItemId == Resource.Id.menu_cancel_drive)
            {
                CancelDrive();
                return true;
            }
            return false;
        }

        private async Task ConnectToSignalRAsync(int driveId)
        {
            _realtime = new DriveRealtimeClient(UriClient.BaseUrl.TrimEnd('/'));


            _realtime.RideRequestReceived += r => RunOnUiThread(() =>
            {
                Toast.MakeText(this, "Ride request received", ToastLength.Short).Show();
                _rideRequestQueue.Enqueue(r);
                ProcessNextRideRequest();
            });

            _realtime.RidePaid += (hitchhikerUserId, driveIdFromMsg) => RunOnUiThread(() =>
            {
                new AndroidX.AppCompat.App.AlertDialog.Builder(this)
                    .SetTitle("Payment received")
                    .SetMessage("✅ Hitchhiker paid for the ride.")
                    .SetCancelable(false)
                    .SetPositiveButton("OK", (_, __) => { })
                    .Create()
                    .Show();
            });



            _realtime.HitchhikerCancelledRide += async (driveIdFromMsg, hitchId, hitchName) =>
                RunOnUiThread(async () =>
                {
                    new AlertDialog.Builder(this)
                        .SetTitle("Ride update")
                        .SetMessage($"{hitchName} has cancelled the ride.")
                        .SetPositiveButton("OK", (_, __) => { })
                        .Show();

                    RemovePassengerFromList(hitchId);
                    RemovePassengerStopsFromMap(hitchId);

                    var loc = _lastKnownLocation;
                    if (loc != null)
                    {
                        try
                        {
                            await RedrawRouteAsync(loc);
                        }
                        catch { }
                    }
                });

            _realtime.HitchhikerMarkedDriverNoShow += (driveIdFromMsg, hitchhikerUserId) =>
                RunOnUiThread(() =>
                    Toast.MakeText(this, "⚠️ Hitchhiker reported you didn’t arrive.", ToastLength.Long).Show()
                );

            // Connect and register
            var driverIdStr = await SecureStorage.GetAsync("user_id");
            var driverUserId = int.Parse(driverIdStr);
            global::Android.Util.Log.Info("PMU", $"[Driver Connect] driverUserId={driverUserId}, driveId={driveId}");
            await _realtime.ConnectAsync(driveId, driverUserId);
        }

        //Makes sure that the requests that come in to the driver are given in 1 by 1 by order of arrival
        private void ProcessNextRideRequest()
        {
            if (_isShowingRideRequest || _rideRequestQueue.Count == 0)
                return;

            var request = _rideRequestQueue.Dequeue();
            _isShowingRideRequest = true;

            ShowRideRequestDialog(request);
        }

        //TODO: Fix the messenger id
        private void ShowRideRequestDialog(RideReqDTO request)
        {
            var name = request.FullName ?? "Unknown";
            var photo = request.ProfilePhotoUrl;
            var rating = request.Rating;

            var container = new LinearLayout(this) { Orientation = Orientation.Horizontal };
            int pad = (int)(16 * Resources.DisplayMetrics.Density);
            container.SetPadding(pad, pad, pad, pad);

            var img = new ImageView(this);
            var imgSize = (int)(64 * Resources.DisplayMetrics.Density);
            img.LayoutParameters = new LinearLayout.LayoutParams(imgSize, imgSize) { RightMargin = pad };
            img.SetImageResource(Resource.Drawable.ic_profile_placeholder); // fallback

            var column = new LinearLayout(this) { Orientation = Orientation.Vertical };
            var txtRating = new TextView(this) { TextSize = 16 };
            txtRating.Text = $"⭐ {rating:0.0}";
            var txtOrigin = new TextView(this) { TextSize = 14 };
            txtOrigin.Text = $"From: {request.Origin ?? "-"}";
            var txtDest = new TextView(this) { TextSize = 14 };
            txtDest.Text = $"To: {request.Destination ?? "-"}";

            column.AddView(txtRating);
            column.AddView(txtOrigin);
            column.AddView(txtDest);

            container.AddView(img);
            container.AddView(column);

            var builder = new AlertDialog.Builder(this)
                .SetTitle($"{name} wants to join your ride")
                .SetView(container);

            builder.SetPositiveButton("Accept", async (sender, args) =>
            {
                try
                {
                    await _realtime.RespondToRideRequestAsync(request.HitchhikerUserId, request.DriveId, true);
                    _isShowingRideRequest = false;

                    // NEW: track passenger locally for the checklist
                    AddOrUpdatePassenger(new PassengerOnRoute
                    {
                        HitchhikerUserId = request.HitchhikerUserId,
                        FullName = request.FullName ?? "Unknown",
                        Origin = request.Origin,
                        Destination = request.Destination,
                        Rating = request.Rating
                    });
                    await SortPassengersByPickupAsync();    // to
                    _passengerAdapter?.NotifyDataSetChanged();

                    // (Optional) add origin/destination markers — you already had similar logic:
                    var originAddr = request.Origin;
                    var destAddr = request.Destination;
                    LatLng? driverStart = null, driverDest = null;

                    if (!string.IsNullOrEmpty(_startAddress))
                    {
                        var s = await _googleApi.GeocodeAsync(_startAddress);
                        if (s != null)
                            driverStart = new LatLng(s.Latitude, s.Longitude);
                    }
                    if (!string.IsNullOrEmpty(_destinationAddress))
                    {
                        var d = await _googleApi.GeocodeAsync(_destinationAddress);
                        if (d != null) driverDest = new LatLng(d.Latitude, d.Longitude);
                    }

                    if (!string.IsNullOrWhiteSpace(originAddr))
                    {
                        var coords = await _googleApi.GeocodeAsync(originAddr);
                        if (coords != null)
                        {
                            var latLng = new LatLng(coords.Latitude, coords.Longitude);
                            bool isDriverStart = driverStart != null &&
                                SphericalUtil.ComputeDistanceBetween(driverStart, latLng) < 25;
                            if (!isDriverStart)
                                AddStopForPassenger(StopType.Pickup, latLng, "Pickup", request.HitchhikerUserId);
                        }
                    }
                    if (!string.IsNullOrWhiteSpace(destAddr))
                    {
                        var coords = await _googleApi.GeocodeAsync(destAddr);
                        if (coords != null)
                        {
                            var latLng = new LatLng(coords.Latitude, coords.Longitude);
                            bool isDriverDest = driverDest != null &&
                                SphericalUtil.ComputeDistanceBetween(driverDest, latLng) < 25;
                            if (!isDriverDest)
                                AddStopForPassenger(StopType.Dropoff, latLng, "Dropoff", request.HitchhikerUserId);
                        }
                    }

                    ProcessNextRideRequest();
                }
                catch (Exception ex)
                {
                    Toast.MakeText(this, "Error accepting: " + ex.Message, ToastLength.Long).Show();
                    _isShowingRideRequest = false;
                }
            });

            //Driver declines hitchhiker
            builder.SetNegativeButton("Decline", async (sender, args) =>
            {
                try
                {
                    await _realtime.RespondToRideRequestAsync(request.HitchhikerUserId, request.DriveId, false);
                }
                catch (Exception ex)
                {
                    Toast.MakeText(this, "Error declining: " + ex.Message, ToastLength.Long).Show();
                }
                _isShowingRideRequest = false;
                ProcessNextRideRequest();
            });

            builder.SetCancelable(false);
            builder.Show();

            if (!string.IsNullOrWhiteSpace(photo))
            {
                Task.Run(async () =>
                {
                    try
                    {
                        using var http = new HttpClient();
                        var bytes = await http.GetByteArrayAsync(photo);
                        var bmp = BitmapFactory.DecodeByteArray(bytes, 0, bytes.Length);
                        RunOnUiThread(() => img.SetImageBitmap(bmp));
                    }
                    catch { /* ignore image errors */ }
                });
            }
        }

        //Adds the passenger to the list or updates(if received multiple requests or other issues)
        private void AddOrUpdatePassenger(PassengerOnRoute p)
        {
            var existing = _passengers.Find(x => x.HitchhikerUserId == p.HitchhikerUserId);
            if (existing == null)
                _passengers.Add(p);
            else
            {
                existing.FullName = p.FullName;
                existing.Origin = p.Origin;
                existing.Destination = p.Destination;
                existing.Rating = p.Rating;
                // keep existing.ShowStatus if already set
            }
        }

        // Sorts the passenger list by earliest to latest.
        private async Task SortPassengersByPickupAsync()
        {
            try
            {
                if (_passengers.Count <= 1)
                    return;
                LatLng from = _lastKnownLocation ?? await _locationTracker.GetLastKnownLocationAsync()
                              ?? await GeocodeStartAsync() ?? new LatLng(0, 0);

                var times = new Dictionary<int, long>();
                foreach (var p in _passengers)
                {
                    if (string.IsNullOrWhiteSpace(p.Origin))
                    {
                        times[p.HitchhikerUserId] = long.MaxValue;
                        continue;
                    }
                    var oc = await _googleApi.GeocodeAsync(p.Origin);
                    if (oc == null)
                    {
                        times[p.HitchhikerUserId] = long.MaxValue;
                        continue;
                    }
                    var t = await _googleApi.GetTravelTimeAsync(from, new LatLng(oc.Latitude, oc.Longitude));
                    times[p.HitchhikerUserId] = t;
                }
                _passengers.Sort((a, b) => times[a.HitchhikerUserId].CompareTo(times[b.HitchhikerUserId]));
            }
            catch { }
        }

        //Turns start address string into coordinates
        private async Task<LatLng?> GeocodeStartAsync()
        {
            if (string.IsNullOrEmpty(_startAddress))
                return null;
            var s = await _googleApi.GeocodeAsync(_startAddress);
            return s == null ? null : new LatLng(s.Latitude, s.Longitude);
        }

        //Adds a stop marker to the map if there isn't one already at that location
        private void AddStopForPassenger(StopType type, LatLng loc, string title, int hitchId)
        {
            // Find existing stop within threshold (same type)
            var counter = _stopCounters.FirstOrDefault(c =>
                c.Type == type &&
                SphericalUtil.ComputeDistanceBetween(c.Center, loc) < StopClusterRadiusMeters);

            if (counter == null)
            {
                var marker = _googleMap.AddMarker(new MarkerOptions()
                    .SetPosition(loc)
                    .SetTitle(title) // "Pickup" or "Dropoff"
                    .SetSnippet("Passengers: 1")
                    .SetIcon(BitmapDescriptorFactory.DefaultMarker(BitmapDescriptorFactory.HueOrange)));

                counter = new StopCounter { Type = type, Center = loc, Marker = marker };
                _stopCounters.Add(counter);
            }

            counter.PassengerIds.Add(hitchId);
            UpdateCounterSnippet(counter);
        }


        private void UpdateCounterSnippet(StopCounter c)
        {
            var count = c.PassengerIds.Count;
            c.Marker.Snippet = count == 1 ? "Passenger: 1" : $"Passengers: {count}";
            if (c.Marker.IsInfoWindowShown)
                c.Marker.ShowInfoWindow();
        }

        //This shows each passenger to be marked as a show or no show
        private void ShowPassengersDialog()
        {
            var ctx = this;
            var listView = LayoutInflater.Inflate(Resource.Layout.simple_recycler, null);
            var rv = listView!.FindViewById<RecyclerView>(Resource.Id.recycler);
            rv.SetLayoutManager(new LinearLayoutManager(ctx));
            _passengerAdapter ??= new HitchhikerStatusAdapter(
                _passengers,
                onShowed: async p => //The hitchhiker showed up
                {
                    p.ShowStatus = true;
                    RunOnUiThread(() => _passengerAdapter?.NotifyDataSetChanged());
                },
                onNoShow: async p => //The hitchhiker didnt show up
                {
                    p.ShowStatus = false;
                    RunOnUiThread(() => _passengerAdapter?.NotifyDataSetChanged());
                    // Add a strike + free seat + notify hitchhiker
                    try
                    {
                        await _realtime.ReportHitchhikerNoShowAsync(_driveId, p.HitchhikerUserId);
                        RunOnUiThread(() => Toast.MakeText(this, $"Marked {p.FullName} as no-show.", ToastLength.Short).Show());
                    }
                    catch (Exception ex)
                    {
                        RunOnUiThread(() => Toast.MakeText(this, "Error: " + ex.Message, ToastLength.Long).Show());
                    }
                }
            );
            rv.SetAdapter(_passengerAdapter);

            _passengerDialog?.Dismiss();
            _passengerDialog = new AlertDialog.Builder(ctx)
                .SetTitle("Pickups order")
                .SetView(listView)
                .SetPositiveButton("Close", (s, e) => { })
                .Create();
            _passengerDialog.Show();
        }

        //Asks the user for location permissions
        private async Task<bool> EnsureLocationPermissionAsync()
        {
            // Already granted?
            if (ContextCompat.CheckSelfPermission(this, Manifest.Permission.AccessFineLocation) == Permission.Granted ||
                ContextCompat.CheckSelfPermission(this, Manifest.Permission.AccessCoarseLocation) == Permission.Granted)
                return true;
            ActivityCompat.RequestPermissions(this, _locationPermissions, RequestLocationId);
            return false;
        }

        public override void OnRequestPermissionsResult(
    int requestCode,
    string[] permissions,
    [global::Android.Runtime.GeneratedEnum] Permission[] grantResults)
        {
            base.OnRequestPermissionsResult(requestCode, permissions, grantResults);

            if (requestCode == RequestLocationId)
            {
                var granted = false;
                if (grantResults != null)
                {
                    for (int i = 0; i < grantResults.Length; i++)
                    {
                        if (grantResults[i] ==Permission.Granted)
                        {
                            granted = true;
                            break;
                        }
                    }
                }

                if (granted)
                {
                    // continue initialization after user pressed "Allow"
                    _ = InitAfterLocationPermissionAsync();
                }
                else
                {
                    Toast
                        .MakeText(this, "Location permission is required to show your route.", ToastLength.Long)!
                        .Show();
                }
            }
        }



        private void EnableMyLocationIfPermitted()
        {
            if (_googleMap == null)
                return;

            bool fineGranted =
                ContextCompat.CheckSelfPermission(this, Manifest.Permission.AccessFineLocation) == Permission.Granted;
            bool coarseGranted =
                ContextCompat.CheckSelfPermission(this, Manifest.Permission.AccessCoarseLocation) == Permission.Granted;

            if (fineGranted || coarseGranted)
            {
                try
                {
                    _googleMap.MyLocationEnabled = true;
                }
                catch 
                { 

                }
            }
        }



        // Removes a passenger from the passengers list
        private void RemovePassengerFromList(int hitchhikerUserId)
        {
            if (_passengers == null)
                return; // your collection
            var removed = _passengers.RemoveAll(p => p.HitchhikerUserId == hitchhikerUserId);
            if (removed > 0)
                _passengerAdapter?.NotifyDataSetChanged();
        }

        //Removes the passenger's marker from the map
        private void RemovePassengerStopsFromMap(int hitchhikerUserId)
        {
            if (_googleMap == null)
                return;

            foreach (var c in _stopCounters)
            {
                if (c.PassengerIds.Remove(hitchhikerUserId))
                {
                    if (c.PassengerIds.Count == 0)
                    {
                        c.Marker.Remove();
                        _stopCounters.Remove(c);
                    }
                    else
                    {
                        UpdateCounterSnippet(c);
                    }
                }
            }
        }

    }

}

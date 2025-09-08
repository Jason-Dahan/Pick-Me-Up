using Android.App;
using Android.Content;
using Android.Gms.Maps.Model;
using Android.OS;
using Android.Widget;
using AndroidX.RecyclerView.Widget;
using Microsoft.AspNetCore.SignalR.Client;
using PickMeUp.Shared.DTO;
using PickMeUp.Shared.Storage;
using AButton = Android.Widget.Button;
using AAutoCompleteTextView = Android.Widget.AutoCompleteTextView;
using PickMeUp.Platforms.Android.Menu;
using PickMeUp.Platforms.Android.Net;
using PickMeUp.Platforms.Android.Api;


namespace PickMeUp.Platforms.Android.Hitchhiker.PlanRide
{
    [Activity(Label = "Plan Ride", Theme = "@style/MainTheme")]
    public class PlanRideActivity : BaseMenuActivity
    {
        // UI
        private AAutoCompleteTextView? originInput;
        private AAutoCompleteTextView? destinationInput;
        private AButton? dateButton;
        private AButton? timeButton;
        private AButton? searchButton;
        private RecyclerView? resultsRecycler;
        private AutocompleteLocation? auto;
        private DateTime selectedDateTimeLocal = DateTime.Now.AddMinutes(10);
        private DrivesApi _drivesApi = new();
        private RideResultsAdapter? adapter;

        private double? _selectedOriginLat, _selectedOriginLng;
        private double? _selectedDestLat, _selectedDestLng;

        // SignalR
        public HubConnection? _hubConnection;

        // Selection
        public int SelectedDriveId { get; set; }
        public int SelectedDriverId { get; set; }

        protected override async void OnCreate(Bundle? savedInstanceState)
        {
            base.OnCreate(savedInstanceState);
            SetContentView(Resource.Layout.plan_ride_layout);
            var hubUrl = string.Concat(UriClient.BaseUrl.TrimEnd('/'), "/hubs/ride");
            global::Android.Util.Log.Info("PMU", $"[HUB] Hitchhiker connecting to: {hubUrl}");
            Toast.MakeText(this, hubUrl, ToastLength.Short).Show();

            _hubConnection = new HubConnectionBuilder()
                .WithUrl(hubUrl)
                .AddJsonProtocol(o => o.PayloadSerializerOptions.PropertyNameCaseInsensitive = true)
                .WithAutomaticReconnect()
                .Build();

            // 1) Wire handlers BEFORE StartAsync
            _hubConnection.On<RideResDTO>("RideRequestResponse", msg =>
            {
                RunOnUiThread(() =>
                {
                    if (msg.Accepted)
                    {
                        // ensure SelectedDriveId is set
                        SelectedDriveId = SelectedDriveId == 0 ? msg.DriveId : SelectedDriveId;

                        // persist active session for hitchhiker
                        ActiveSession.SaveHitchhiker(SelectedDriveId, SelectedDriverId);

                        var intent = new Intent(this, typeof(HitchhikerActivity));
                        intent.PutExtra("driveId", SelectedDriveId);
                        intent.PutExtra("driverId", SelectedDriverId);
                        intent.SetFlags(ActivityFlags.ClearTop | ActivityFlags.NewTask | ActivityFlags.SingleTop);
                        StartActivity(intent);
                    }
                    else
                    {
                        Toast.MakeText(this, msg.Reason ?? "Driver declined your request.", ToastLength.Long).Show();
                        _ = DoSearchAsync();
                    }
                });
            });
            _hubConnection.Reconnected += async _ =>
            {
                try
                {
                    var hitchIdStr2 = await SecureStorage.GetAsync("user_id");
                    if (int.TryParse(hitchIdStr2, out var hitchId2))
                        await _hubConnection.InvokeAsync("RegisterUser", hitchId2);

                    if (SelectedDriveId != 0)
                        await _hubConnection.InvokeAsync("JoinDriveGroup", SelectedDriveId);
                }
                catch { }
            };

            // 2) Start connection AFTER handlers are set
            await _hubConnection.StartAsync();

            // 3) Register this user (so hub can message your user-group)
            var hitchIdStr = await SecureStorage.GetAsync("user_id");
            if (string.IsNullOrWhiteSpace(hitchIdStr))
            {
                Toast.MakeText(this, "You must be logged in.", ToastLength.Long).Show();
                Finish();
                return;
            }
            int hitchId = int.Parse(hitchIdStr);
            await _hubConnection.InvokeAsync("RegisterUser", hitchId);

            // UI wiring
            originInput = FindViewById<AAutoCompleteTextView>(Resource.Id.originInput);
            destinationInput = FindViewById<AAutoCompleteTextView>(Resource.Id.destinationInput);
            dateButton = FindViewById<AButton>(Resource.Id.dateButton);
            timeButton = FindViewById<AButton>(Resource.Id.timeButton);
            searchButton = FindViewById<AButton>(Resource.Id.searchButton);
            resultsRecycler = FindViewById<RecyclerView>(Resource.Id.resultsRecycler);



            auto = new AutocompleteLocation(this, new GoogleApi());

            auto.AttachTo(originInput, requireNonEmpty: true, onPlaceResolved: (lat, lng, addr) =>
            {
                _selectedOriginLat = lat;
                _selectedOriginLng = lng;
            });

            // destination
            auto.AttachTo(destinationInput, requireNonEmpty: true, onPlaceResolved: (lat, lng, addr) =>
            {
                _selectedDestLat = lat;
                _selectedDestLng = lng;
            });

            dateButton!.Text = selectedDateTimeLocal.ToString("yyyy-MM-dd");
            timeButton!.Text = selectedDateTimeLocal.ToString("HH:mm");



            adapter = new RideResultsAdapter(this, new List<DriveDto>())
            {
                OnItemClick = async drive =>
                {
                    try
                    {
                        var hitchhikerUserIdStr = await SecureStorage.GetAsync("user_id");
                        global::Android.Util.Log.Debug("PickMeUp", $"user_id raw value = '{hitchhikerUserIdStr}'");

                        if (string.IsNullOrWhiteSpace(hitchhikerUserIdStr) ||
                            !int.TryParse(hitchhikerUserIdStr, out var hitchhikerUserId) ||
                            hitchhikerUserId <= 0)
                        {
                            global::Android.Util.Log.Warn("PickMeUp", "Login check failed — invalid user_id");
                            Toast.MakeText(this, "You must be logged in.", ToastLength.Short).Show();
                            return;
                        }

                        global::Android.Util.Log.Info("PickMeUp", $"Parsed hitchhikerUserId = {hitchhikerUserId}");


                        SelectedDriveId = drive.Id;
                        SelectedDriverId = drive.DriverId;
                        var originText = originInput!.Text?.Trim() ?? "";
                        var destText = destinationInput!.Text?.Trim() ?? "";

                        await _hubConnection!.InvokeAsync("JoinDriveGroup", drive.Id);
                        if (!await EnsureNotBannedAsync()) return;
                        global::Android.Util.Log.Info("PMU", $"[SendRideRequest] to driverId={drive.DriverId}, hitchhikerUserId={hitchhikerUserId}, driveId={drive.Id}");
                        await _hubConnection!.InvokeAsync("SendRideRequest", drive.DriverId, hitchhikerUserId, drive.Id, originText, destText);

                        Toast.MakeText(this, "Request sent. Waiting for driver...", ToastLength.Short).Show();
                    }
                    catch (Exception ex)
                    {
                        Toast.MakeText(this, $"Error: {ex.Message}", ToastLength.Long).Show();
                    }
                }
            };

            resultsRecycler!.SetLayoutManager(new LinearLayoutManager(this));
            resultsRecycler!.SetAdapter(adapter);

            dateButton!.Click += (s, e) =>
            {
                var now = selectedDateTimeLocal;
                var dlg = new DatePickerDialog(this, (sender, args) =>
                {
                    selectedDateTimeLocal = new DateTime(args.Year, args.Month + 1, args.DayOfMonth,
                                                         selectedDateTimeLocal.Hour, selectedDateTimeLocal.Minute, 0);
                    dateButton!.Text = selectedDateTimeLocal.ToString("yyyy-MM-dd");
                }, now.Year, now.Month - 1, now.Day);
                dlg.Show();
            };

            timeButton!.Click += (s, e) =>
            {
                var now = selectedDateTimeLocal;
                var dlg = new TimePickerDialog(this, (sender, args) =>
                {
                    selectedDateTimeLocal = new DateTime(selectedDateTimeLocal.Year, selectedDateTimeLocal.Month,
                                                         selectedDateTimeLocal.Day, args.HourOfDay, args.Minute, 0);
                    timeButton!.Text = selectedDateTimeLocal.ToString("HH:mm");
                }, now.Hour, now.Minute, true);
                dlg.Show();
            };

            searchButton!.Click += async (s, e) => await DoSearchAsync();
        }

        //Checks that the user is not banned
        private async Task<bool> EnsureNotBannedAsync()
        {
            var userIdStr = await SecureStorage.GetAsync("user_id");
            if (string.IsNullOrWhiteSpace(userIdStr)) { /* prompt login */ return false; }

            var http = UriClient.Client;
            var res = await http.GetAsync($"api/account/status/{userIdStr}");
            if (!res.IsSuccessStatusCode) return true; // be permissive on network hiccups

            var json = await res.Content.ReadAsStringAsync();
            var status = System.Text.Json.JsonSerializer.Deserialize<AccountStatusDto>(json,
                new System.Text.Json.JsonSerializerOptions { PropertyNameCaseInsensitive = true });

            if (status?.BannedUntilUtc <= DateTime.UtcNow)
            {
                var until = status.BannedUntilUtc?.ToLocalTime().ToString("g");
                Toast.MakeText(this, $"You are banned until {until}.", ToastLength.Long).Show();
                return false;
            }
            return true;
        }

        //Handles the search of ride planning.
        private async Task DoSearchAsync()
        {
            try
            {
                var originText = originInput!.Text?.Trim();
                var destText = destinationInput!.Text?.Trim();

                if (string.IsNullOrWhiteSpace(originText) || string.IsNullOrWhiteSpace(destText))
                {
                    Toast.MakeText(this, "Please enter origin and destination.", ToastLength.Short).Show();
                    return;
                }

                // Convert the user-selected local time to UTC for server query
                var tzOffset = TimeZoneInfo.Local.GetUtcOffset(selectedDateTimeLocal);
                var desiredUtc = selectedDateTimeLocal - tzOffset;

                var mapsService = new GoogleApi();
                if (!_selectedOriginLat.HasValue || !_selectedOriginLng.HasValue ||
    !_selectedDestLat.HasValue || !_selectedDestLng.HasValue)
                {
                    Toast.MakeText(this, "Please pick origin and destination from suggestions.", ToastLength.Short).Show();
                    return;
                }

                var originCoords = new LatLng(_selectedOriginLat!.Value, _selectedOriginLng!.Value);
                var destinationCoords = new LatLng(_selectedDestLat!.Value, _selectedDestLng!.Value);


                if (originCoords == null || destinationCoords == null)
                {
                    Toast.MakeText(this, "Could not find one of the locations.", ToastLength.Long).Show();
                    return;
                }
                var desiredUtcKind = DateTime.SpecifyKind(desiredUtc, DateTimeKind.Utc);
                // (Server may return a broad set—good. We'll filter by pickup ETA locally.)
                var drives = await _drivesApi.SearchByPickupAsync(
    pickupLat: originCoords.Latitude,
    pickupLng: originCoords.Longitude,
    desiredUtc: desiredUtcKind,
    windowMinutes: 15,
    minSeats: 1
);
                if (drives == null || drives.Count == 0)
                {
                    adapter!.Update(new List<DriveDto>());
                    Toast.MakeText(this, "No rides found.", ToastLength.Short).Show();
                    return;
                }

                var windowMinutes = 30;                    // ±30 min window
                var filtered = new List<DriveDto>();

                foreach (var drive in drives)
                {
                    var startCoords = await mapsService.GeocodeAsync(drive.StartLocation);
                    if (startCoords == null)
                    {
                        drive.PickupEtaDisplay = "ETA unavailable";
                        continue;
                    }

                    // travel time from driver start to YOUR origin
                    var travelSeconds = await mapsService.GetTravelTimeAsync(
                        new LatLng(startCoords.Latitude, startCoords.Longitude),
                        new LatLng(originCoords.Latitude, originCoords.Longitude)
                    );

                  
                    var departureUtc = drive.DepartureTimeUtc.ToUniversalTime();
                    var pickupArrivalLocal = departureUtc.AddSeconds(travelSeconds).ToLocalTime();


                    // decorate row text
                    var now = DateTime.Now;
                    var diffMin = (int)Math.Max(0, (pickupArrivalLocal - now).TotalMinutes);
                    drive.PickupEtaDisplay = $"Arrives at {pickupArrivalLocal:HH:mm} ({diffMin} min)";

                    var delta = Math.Abs((pickupArrivalLocal - selectedDateTimeLocal).TotalMinutes);
                    if (delta <= windowMinutes)
                        filtered.Add(drive);
                }

                // Optional: sort by closeness to selected time
                filtered.Sort((a, b) =>
                {
                    DateTime parse(string s)
                    {
                        return DateTime.MinValue; // replace if you add a field
                    }
                    return 0;
                });

                adapter!.Update(filtered);
                if (filtered.Count == 0)
                    Toast.MakeText(this, "No rides within ±15 minutes of your time.", ToastLength.Short).Show();
            }
            catch (Exception ex)
            {
                Toast.MakeText(this, $"Error: {ex.Message}", ToastLength.Long).Show();
            }
        }

    }
}

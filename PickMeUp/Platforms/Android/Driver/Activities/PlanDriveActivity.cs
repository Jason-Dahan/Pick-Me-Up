using Android.App;
using Android.Content;
using Android.Gms.Maps.Model;
using Android.OS;
using Android.Widget;
using Newtonsoft.Json;
using PickMeUp.Platforms.Android.Api;
using PickMeUp.Platforms.Android.Authentication;
using PickMeUp.Platforms.Android.Driver.Intents;
using PickMeUp.Platforms.Android.Menu;
using PickMeUp.Shared.DTO;
using Button = Android.Widget.Button;
/*This class represents the page that the driver plans a drive */

namespace PickMeUp.Platforms.Android.Driver.Activities
{
    [Activity(Label = "Plan Your Drive", Theme = "@style/MainTheme")]
    public class PlanDriveActivity : BaseMenuActivity
    {
        //UI
        private Button? _datePicker;
        private Button? _timePicker;
        private Button? _submitButton;
        private Spinner? _vehicleSpinner;

        //UI Logic
        private AutoCompleteTextView? _startLocationInput;
        private AutoCompleteTextView? _destinationInput;
        private EditText? _seatsInput;
        private EditText? _tollInput;
        private DateTime _selectedDateTime = DateTime.Now.AddMinutes(10);
        private List<VehicleDto> _vehicles = new List<VehicleDto>();
        private int _selectedVehicleId = -1;

        private List<PlacePredictionDto> _destPredictions = new();
        private string? _destSessionToken;

        //Account status
        private DateTime? _bannedUntilUtc;

        // store resolved destination coords
        private double? _selectedDestLat, _selectedDestLng;
        private List<PlacePredictionDto> _startPredictions = new();
        private string? _startSessionToken;
        private double? _startLat, _startLng;


        //Validation
        private DrivePlanValidator _validate = new();

        //Service
        private GoogleApi _googleApi = new();
        private VehiclesApi _vehiclesApi = new VehiclesApi(async ct => await SecureStorage.GetAsync("auth_token"));
        private DrivesApi _drivesApi = new();
        private AccountApi _accountApi = new();

        protected override async void OnCreate(Bundle? savedInstanceState)
        {
            base.OnCreate(savedInstanceState);
            SetContentView(Resource.Layout.plan_drive_layout);

            // Bind UI elements
            _destinationInput = FindViewById<AutoCompleteTextView>(Resource.Id.destinationInput);
            _datePicker = FindViewById<Button>(Resource.Id.datePicker);
            _timePicker = FindViewById<Button>(Resource.Id.timePicker);
            _seatsInput = FindViewById<EditText>(Resource.Id.seatsInput);
            _tollInput = FindViewById<EditText>(Resource.Id.tollInput);
            _submitButton = FindViewById<Button>(Resource.Id.submitButton);
            _startLocationInput = FindViewById<AutoCompleteTextView>(Resource.Id.startLocationInput);
            _vehicleSpinner = FindViewById<Spinner>(Resource.Id.vehicleSpinner);

            await LoadVehiclesAsync();

            //Check ban status once the screen opens (disables form + shows message if banned)
            await EnsureBanStatusAsync(showDialogIfBanned: true);

            //Updates vehicle
            _vehicleSpinner!.ItemSelected += (s, e) =>
            {
                if (_vehicles.Count > e.Position) //e.Position is the zero based index
                {
                    _selectedVehicleId = _vehicles[e.Position].Id;
                }
            };

            _datePicker!.Text = _selectedDateTime.ToString("yyyy-MM-dd");
            _timePicker!.Text = _selectedDateTime.ToString("HH:mm");

            //Since useCurrentLocation is default enabled- disable typing in start location
            _startLocationInput!.Enabled = true;
            _startLocationInput.Focusable = true;

            //Flipping current location switch

            //Can only select one start location, handles the start text
            _startLocationInput.Threshold = 1;
            _startLocationInput.TextChanged += async (s, e) =>
            {
                var query = _startLocationInput.Text?.Trim();
                if (string.IsNullOrWhiteSpace(query)) return;

                // Assuming AutocompleteAsync(query, sessionToken) returns List<PlacePredictionDto>
                var preds = await _googleApi.AutocompleteAsync(query, _startSessionToken);
                _startPredictions = preds ?? new List<PlacePredictionDto>(); // keep full objects (desc + placeId)

                // Adapter needs strings: map to Description
                var items = _startPredictions.Select(p => p.Description).ToList();
                var adapter = new ArrayAdapter<string>(this, global::Android.Resource.Layout.SimpleDropDownItem1Line, items);
                _startLocationInput.Adapter = adapter;
                _startLocationInput.ShowDropDown();
            };

            _startLocationInput.ItemClick += async (s, e) =>
            {
                if (e.Position < 0 || e.Position >= _startPredictions.Count) return;

                var picked = _startPredictions[e.Position];
                // Adjust method name/signature if your GoogleApi differs:
                var details = await _googleApi.GetPlaceDetailsAsync(picked.PlaceId, _startSessionToken);
                if (details == null) return;

                _startLocationInput.Text = details.Address;
                _startLocationInput.SetSelection(_startLocationInput.Text?.Length ?? 0);

                _startLat = details.Latitude;
                _startLng = details.Longitude;

                _startSessionToken = null; // end session after selection
            };

            _startLocationInput.FocusChange += (s, e) =>
            {
                if (e.HasFocus)
                    _startSessionToken = Guid.NewGuid().ToString(); // begin session
                else
                    _startSessionToken = null;                      // end session
            };

            //Handles selected date
            _datePicker.Click += (s, e) =>
            {
                var now = _selectedDateTime;
                var dlg = new DatePickerDialog(this, (sender, args) =>
                {
                    //Creates a DateTime from the selected date
                    _selectedDateTime = new DateTime(args.Year, args.Month, args.DayOfMonth,
                                                         _selectedDateTime.Hour, _selectedDateTime.Minute, 0); //Use the previous type selected
                    _datePicker.Text = _selectedDateTime.ToString("yyyy-MM-dd");
                }, now.Year, now.Month - 1, now.Day);
                dlg.Show();
            };

            // Time picker handling
            _timePicker.Click += (s, e) =>
            {
                var dlg = new TimePickerDialog(this, (sender, args) =>
                {
                    _selectedDateTime = new DateTime(_selectedDateTime.Year, _selectedDateTime.Month, _selectedDateTime.Day,
                                                         args.HourOfDay, args.Minute, 0);
                    _timePicker.Text = _selectedDateTime.ToString("HH:mm");
                }, _selectedDateTime.Hour, _selectedDateTime.Minute, true);
                dlg.Show();
            };

            //Destination must be one selection
            _destinationInput!.Threshold = 1;
            _destinationInput.TextChanged += async (s, e) =>
            {
                var query = _destinationInput.Text?.Trim();
                if (string.IsNullOrWhiteSpace(query)) return;

                // same session token as ItemClick
                var preds = await _googleApi.AutocompleteAsync(query, _destSessionToken);
                _destPredictions = preds ?? new List<PlacePredictionDto>();

                // display only strings
                var items = _destPredictions.Select(p => p.Description).ToList();
                var adapter = new ArrayAdapter<string>(this, global::Android.Resource.Layout.SimpleDropDownItem1Line, items);
                _destinationInput.Adapter = adapter;
                _destinationInput.ShowDropDown();
            };
            _destinationInput.ItemClick += async (s, e) =>
            {
                if (_destPredictions == null || e.Position < 0 || e.Position >= _destPredictions.Count) return;

                var picked = _destPredictions[e.Position];
                var details = await _googleApi.GetPlaceDetailsAsync(picked.PlaceId, _destSessionToken);
                if (details == null) return;

                _destinationInput.Text = details.Address;
                _destinationInput.SetSelection(_destinationInput.Text?.Length ?? 0);

                // TODO: store coords for later use:
                _selectedDestLat = details.Latitude;
                _selectedDestLng = details.Longitude;

                _destSessionToken = null; // end session after selection
            };

            _destinationInput.Threshold = 1;
            _destinationInput.FocusChange += (s, e) =>
            {
                if (e.HasFocus)
                    _destSessionToken = Guid.NewGuid().ToString();  // begin Places session
                else
                    _destSessionToken = null;                       // end session when leaving field
            };


            //Submit handling
            _submitButton!.Click += async (s, e) =>
            {
                //re-check ban status right before submitting
                await EnsureBanStatusAsync(showDialogIfBanned: true);
                if (_bannedUntilUtc>DateTime.UtcNow)
                    return;
                //Gets the data ready to send to validation
                string start = _startLocationInput?.Text?.Trim() ?? "";
            
                System.Diagnostics.Debug.WriteLine($"[DEBUG] Raw startLocationInput.Text = '{_startLocationInput?.Text}'");
                string destination = _destinationInput?.Text?.Trim() ?? "";
                string seatsStr = _seatsInput?.Text?.Trim() ?? "";
                string tollStr = _tollInput?.Text?.Trim() ?? "";

                // Validate form
                var validationResult = await _validate.ValidateInputsAsync(start, destination, _selectedDateTime, seatsStr, tollStr, _googleApi);
                System.Diagnostics.Debug.WriteLine($"[DEBUG] ValidationResult.IsValid = {validationResult.IsValid}");
                System.Diagnostics.Debug.WriteLine($"[DEBUG] ValidationResult.Start = '{validationResult.Start}'");

                //Checks the result
                if (!validationResult.IsValid)
                {
                    Toast.MakeText(this, validationResult.ErrorMessage, ToastLength.Long)!.Show();
                    return;
                }
                LatLng originCoords = await _googleApi.GeocodeAsync(validationResult.Start);
                System.Diagnostics.Debug.WriteLine($"[DEBUG] GPS originCoords = {(originCoords == null ? "NULL" : originCoords.Latitude + "," + originCoords.Longitude)}");
                var destCoords = await _googleApi.GeocodeAsync(destination);

                if (originCoords == null || destCoords == null)
                {
                    Toast.MakeText(this, "Unable to find coordinates", ToastLength.Long)!.Show();
                    return;
                }

                string encodedPolyline = await _googleApi.GetEncodedPolylineAsync(originCoords, destCoords);
                System.Diagnostics.Debug.WriteLine("Final Start Location: " + encodedPolyline);

                if (_selectedVehicleId <= 0)
                {
                    Toast.MakeText(this, "Please select a vehicle before continuing.", ToastLength.Short)!.Show();
                    return;
                }

                var dto = new DriveDto
                {
                    StartLocation = validationResult.Start,
                    Destination = _destinationInput.Text,
                    DepartureTimeUtc = _selectedDateTime.ToUniversalTime(),
                    Seats = validationResult.Seats,
                    Toll = validationResult.Toll,
                    EncodedPolyline = encodedPolyline,
                    VehicleId = _selectedVehicleId
                };

                // Print to logcat
                string json = JsonConvert.SerializeObject(dto, Formatting.Indented);
                global::Android.Util.Log.Debug("PlanDrive", "DriveDto being sent:\n" + json);

                int? driveId = await SubmitDriveToApiAsync(dto);
                if (driveId == null) //Failed to create
                {
                    Toast.MakeText(this, "Drive creation failed", ToastLength.Long)!.Show();
                    return;
                }
                var intent = new DriveIntentBuilder(this)
                .SetDestination(destination)
                .SetCustomStart(start)
                .SetDepartureTime(_selectedDateTime)
                .SetSeats(validationResult.Seats)
                .SetToll(validationResult.Toll)
                .SetOrigin(originCoords.Latitude, originCoords.Longitude)
                .SetDriveId(driveId.Value)
                .Build();
   
                StartActivity(intent); //Move to DriverActivity
                Finish();
            };
        }

        //Adds drive to DB
        private async Task<int?> SubmitDriveToApiAsync(DriveDto drive)
        {
            var token = await SecureStorage.GetAsync("auth_token");
            if (string.IsNullOrWhiteSpace(token))
            {
                Toast.MakeText(this, "Not logged in", ToastLength.Short)!.Show();
                var i = new Intent(this, typeof(LoginActivity));
                i.SetFlags(ActivityFlags.ClearTop | ActivityFlags.NewTask | ActivityFlags.ClearTask);
                StartActivity(i);
                Finish();
                return null;
            }

            _drivesApi.SetBearerToken(token);

            var driveId = await _drivesApi.CreateAsync(drive);
            if (driveId > 0)
            {
                Toast.MakeText(this, "Drive saved!", ToastLength.Short)!.Show();
                return driveId;
            }

            Toast.MakeText(this, "Error saving drive", ToastLength.Short)!.Show();
            return null;
        }

        private async Task LoadVehiclesAsync()
        {
            try
            {
                var token = await SecureStorage.GetAsync("auth_token");
                if (string.IsNullOrWhiteSpace(token))
                {
                    Toast.MakeText(this, "Not logged in", ToastLength.Short)!.Show();
                    var i = new Intent(this, typeof(LoginActivity));
                    i.SetFlags(ActivityFlags.ClearTop | ActivityFlags.NewTask | ActivityFlags.ClearTask);
                    StartActivity(i);
                    Finish();
                    return;
                }

                _drivesApi.SetBearerToken(token);
                var vehicles = await _vehiclesApi.GetMineAsync();

                if (vehicles.Count == 0)
                {
                    Toast.MakeText(this, "No vehicles found. Please add one in your profile.", ToastLength.Long)!.Show();
                    StartActivity(new Intent(this, typeof(EditProfileActivity)));
                    Finish();
                    return;
                }

                // Build names
                var vehicleNames = vehicles.Select(v => $"{v.Make} {v.Model} ({v.LicensePlate})").ToList();

                // Use proper item & dropdown layouts
                var adapter = new ArrayAdapter<string>(this, global::Android.Resource.Layout.SimpleSpinnerItem, vehicleNames);
                adapter.SetDropDownViewResource(global::Android.Resource.Layout.SimpleSpinnerDropDownItem);
                _vehicleSpinner!.Adapter = adapter;

                // Default selection and keep selectedVehicleId in sync
                _vehicleSpinner.SetSelection(0);
                _selectedVehicleId = vehicles[0].Id;

                _vehicleSpinner.ItemSelected += (s, e) =>
                {
                    _selectedVehicleId = vehicles[e.Position].Id;
                };
            }
            catch (UnauthorizedAccessException)
            {
                Toast.MakeText(this, "Session expired. Please log in again.", ToastLength.Long)!.Show();
                var i = new Intent(this, typeof(LoginActivity));
                i.SetFlags(ActivityFlags.ClearTop | ActivityFlags.NewTask | ActivityFlags.ClearTask);
                StartActivity(i);
                Finish();
            }
            catch (global::Android.OS.OperationCanceledException)
            {
                Toast.MakeText(this, "Request canceled or timed out.", ToastLength.Short)!.Show();
            }
            catch (HttpRequestException)
            {
                Toast.MakeText(this, "Network error. Check your connection.", ToastLength.Short)!.Show();
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine(ex);
                Toast.MakeText(this, "Failed to load vehicles", ToastLength.Short)!.Show();
            }
        }

        // Enable/disable the entire form with one call
        private void SetFormEnabled(bool enabled)
        {
                _startLocationInput.Enabled = enabled;
                _startLocationInput.Focusable = enabled;
                _startLocationInput.FocusableInTouchMode = enabled;
            _destinationInput!.Enabled = enabled;
            _datePicker!.Enabled = enabled;
            _timePicker!.Enabled = enabled;
            _seatsInput!.Enabled = enabled;
            _tollInput!.Enabled = enabled;
            _submitButton!.Enabled = enabled;
            _vehicleSpinner!.Enabled = enabled;
        }

        // Hits your backend to check if the user is banned; disables UI and shows a dialog if so
        private async Task EnsureBanStatusAsync(bool showDialogIfBanned = true)
        {
            try
            {
                var userIdStr = await SecureStorage.GetAsync("user_id");
                if (string.IsNullOrWhiteSpace(userIdStr))
                    return;
                if (!int.TryParse(userIdStr, out var userId) || userId <= 0)
                    return;

                var token = await SecureStorage.GetAsync("auth_token");
                if (string.IsNullOrWhiteSpace(token))
                {
                    Toast.MakeText(this, "Session expired. Please log in again.", ToastLength.Long)!.Show();
                    var i = new Intent(this, typeof(LoginActivity));
                    i.SetFlags(ActivityFlags.ClearTop | ActivityFlags.NewTask | ActivityFlags.ClearTask);
                    StartActivity(i);
                    Finish();
                    return;
                }

                _drivesApi.SetBearerToken(token);

                var status = await _accountApi.GetStatusAsync(userId);
                if (status is null)
                {
                    // Network/auth/problem → don’t block; server will still validate on submit.
                    return;
                }

                _bannedUntilUtc = status.BannedUntilUtc;

                if (_bannedUntilUtc>DateTime.UtcNow)
                {
                    SetFormEnabled(false);

                    if (showDialogIfBanned)
                    {
                        var untilLocal = _bannedUntilUtc?.ToLocalTime().ToString("g") ?? "unknown";
                        new AndroidX.AppCompat.App.AlertDialog.Builder(this)?
                            .SetTitle("You’re temporarily banned")?
                            .SetMessage($"You’re banned until {untilLocal} due to strikes.\n\nYou won’t be able to create a drive until the ban expires.")?
                            .SetPositiveButton("OK", (s, e) => { })
                            .Show();
                    }
                }
                else
                {
                    SetFormEnabled(true);
                }
            }
            catch (global::Android.OS.OperationCanceledException)
            {
                Toast.MakeText(this, "Action cancelled.", ToastLength.Long)!.Show();
                // timed out or canceled; don’t block the user
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine(ex);
                // fail-open: server still enforces ban on POST
            }
        }
    }
}

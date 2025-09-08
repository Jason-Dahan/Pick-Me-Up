using System.Text;
using Android.App;
using Android.Content;
using Android.OS;
using Android.Widget;
using Newtonsoft.Json;
using PickMeUp.Platforms.Android.Common; 
using PickMeUp.Platforms.Android.Net; 
using PickMeUp.Shared.DTO;
using Button = Android.Widget.Button;
using ListView = Android.Widget.ListView;
using SecureStorage = Microsoft.Maui.Storage.SecureStorage;
using PickMeUp.Platforms.Android.Api;

namespace PickMeUp.Platforms.Android.Menu
{
    [Activity(Label = "Edit Profile", Theme = "@style/MainTheme")]
    public class EditProfileActivity : Activity
    {
        private ImageView _profileImage = null!;
        private TextView _fullNameText = null!;
        private TextView _ratingText = null!;
        private TextView _strikesText = null!;
        private Button _changePhotoButton = null!;
        private Button _uploadLicenseButton = null!;
        private Button _addVehicleButton = null!;
        private ListView _vehiclesList = null!;

        private VehiclesApi _vehiclesApi;
        private ProfileApi _profileApi;

        private const int PickImageId = 1000;
        private const int AddVehicleRequestCode = 2001;

        protected override async void OnCreate(Bundle? savedInstanceState)
        {
            base.OnCreate(savedInstanceState);
            SetContentView(Resource.Layout.edit_profile_layout);

            // Safe view lookups (non-null) via your helper
            _profileImage = this.FindRequiredView<ImageView>(Resource.Id.profileImage, nameof(_profileImage));
            _fullNameText = this.FindRequiredView<TextView>(Resource.Id.fullNameText, nameof(_fullNameText));
            _ratingText = this.FindRequiredView<TextView>(Resource.Id.ratingText, nameof(_ratingText));
            _strikesText = this.FindRequiredView<TextView>(Resource.Id.strikesText, nameof(_strikesText));
            _changePhotoButton = this.FindRequiredView<Button>(Resource.Id.changePhotoButton, nameof(_changePhotoButton));
            _uploadLicenseButton = this.FindRequiredView<Button>(Resource.Id.uploadLicenseButton, nameof(_uploadLicenseButton));
            _vehiclesList = this.FindRequiredView<ListView>(Resource.Id.vehiclesList, nameof(_vehiclesList));
            _addVehicleButton = this.FindRequiredView<Button>(Resource.Id.addVehicleButton, nameof(_addVehicleButton));

            _profileApi = new ProfileApi(async ct => await SecureStorage.GetAsync("auth_token"));
            _vehiclesApi = new VehiclesApi(async ct => await SecureStorage.GetAsync("auth_token"));

            await LoadProfileAsync();

            _addVehicleButton.Click += (_, __) =>
            {
                var intent = new Intent(this, typeof(AddVehicleActivity));
                StartActivityForResult(intent, AddVehicleRequestCode);
            };

            _changePhotoButton.Click += (_, __) =>
            {
                var intent = new Intent();
                intent.SetType("image/*");
                intent.SetAction(Intent.ActionGetContent);
                StartActivityForResult(Intent.CreateChooser(intent, "Select Profile Picture"), PickImageId);
            };

            _uploadLicenseButton.Click += async (_, __) =>
            {
                try
                {
                    // Attach bearer from secure storage
                    await _profileApi.SubmitLicenseAsync();
                    Toast.MakeText(this, "Driver's License submitted.", ToastLength.Short)?.Show();
                    await LoadProfileAsync();
                }
                catch (ApiException ex)
                {
                    Toast.MakeText(this, ex.Body ?? ex.Message, ToastLength.Long)?.Show();
                }
                catch (Exception ex)
                {
                    Toast.MakeText(this, ex.Message, ToastLength.Long)?.Show();
                }
            };
        }

        private async Task LoadProfileAsync()
        {
            try
            {
                var profile = await _profileApi.GetMeAsync();
                BindProfile(profile);
            }
            catch (ApiException ex)
            {
                Toast.MakeText(this, $"Failed to load profile: {ex.Body ?? ex.Message}", ToastLength.Long)?.Show();
            }
            catch (Exception ex)
            {
                Toast.MakeText(this, ex.Message, ToastLength.Long)?.Show();
            }
        }

        private void BindProfile(ProfileDto? profile)
        {
            // Null-safe binding
            _fullNameText.Text = profile?.FullName ?? string.Empty;

            if (profile == null)
            {
                _ratingText.Text = "Rating: —";
                _strikesText.Text = "Strikes: 0";
                _uploadLicenseButton.SetBackgroundColor(global::Android.Graphics.Color.ParseColor("#F44336")); // Red
                _vehiclesList.Adapter = new VehicleAdapter(this, new List<VehicleDto>(), _ => { });
                return;
            }

            _ratingText.Text = $"Rating: {profile.Rating:F1} ⭐ ({profile.RatingCount})";
            _strikesText.Text = $"Strikes: {profile.StrikeCount}";
            var accepted = profile.LicenseScanAccepted == true;
            _uploadLicenseButton.SetBackgroundColor(
                global::Android.Graphics.Color.ParseColor(accepted ? "#4CAF50" : "#F44336") // Green / Red
            );

            var items = profile.Vehicles ?? new List<VehicleDto>();
            _vehiclesList.Adapter = new VehicleAdapter(
                this,
                items,
                async vehicle =>
                {
                    await _vehiclesApi.RemoveAsync(vehicle.Id);
                    await LoadProfileAsync();
                }
            );
        }

        protected override async void OnActivityResult(int requestCode, Result resultCode, Intent? data)
        {
            base.OnActivityResult(requestCode, resultCode, data);

            try
            {
                switch (requestCode)
                {
                    case AddVehicleRequestCode when resultCode == Result.Ok:
                        await LoadProfileAsync();
                        break;

                    case PickImageId when resultCode == Result.Ok && data?.Data is global::Android.Net.Uri uri:
                        {
                            using var stream = ContentResolver!.OpenInputStream(uri);
                            if (stream != null)
                            {
                                var bmp = await global::Android.Graphics.BitmapFactory.DecodeStreamAsync(stream);
                                _profileImage.SetImageBitmap(bmp);
                                // Optionally: upload the image here
                            }
                            break;
                        }
                }
            }
            catch (Exception ex)
            {
                Toast.MakeText(this, ex.Message, ToastLength.Long)?.Show();
            }
        }

    }
}

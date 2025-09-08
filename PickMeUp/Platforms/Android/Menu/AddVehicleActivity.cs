using Android.App;
using Android.OS;
using Android.Widget;
using PickMeUp.Platforms.Android.Api;
using PickMeUp.Platforms.Android.Common;
using PickMeUp.Shared.DTO;
using Button = Android.Widget.Button;

namespace PickMeUp.Platforms.Android.Menu
{
    [Activity(Label = "Add Vehicle", Theme = "@style/MainTheme")]
    public class AddVehicleActivity : Activity
    {
        private EditText _makeInput = null!;
        private EditText _modelInput = null!;
        private EditText _colorInput = null!;
        private EditText _plateInput = null!;
        private Button _saveButton = null!;
        private VehiclesApi _vehiclesApi = new VehiclesApi(async ct => await SecureStorage.GetAsync("auth_token"));

        protected override void OnCreate(Bundle? savedInstanceState)
        {
            base.OnCreate(savedInstanceState);
            SetContentView(Resource.Layout.add_vehicle_layout);

            _makeInput = this.FindRequiredView<EditText>(Resource.Id.makeInput, nameof(_makeInput));
            _modelInput = this.FindRequiredView<EditText>(Resource.Id.modelInput, nameof(_modelInput));
            _colorInput = this.FindRequiredView<EditText>(Resource.Id.colorInput, nameof(_colorInput));
            _plateInput = this.FindRequiredView<EditText>(Resource.Id.plateInput, nameof(_plateInput));
            _saveButton = this.FindRequiredView<Button>(Resource.Id.saveVehicleButton, nameof(_saveButton));

            _saveButton.Click += async (_, __) => await SaveVehicleAsync();
        }

        private async Task SaveVehicleAsync()
        {
            try
            {
                var vehicle = new VehicleDto
                {
                    Make = _makeInput.Text?.Trim() ?? string.Empty,
                    Model = _modelInput.Text?.Trim() ?? string.Empty,
                    Color = _colorInput.Text?.Trim() ?? string.Empty,
                    LicensePlate = _plateInput.Text?.Trim() ?? string.Empty
                };


                var newId = await _vehiclesApi.AddAsync(vehicle);

                Toast.MakeText(this, "Vehicle added successfully!", ToastLength.Short)?.Show();
                SetResult(Result.Ok);
                Finish();
            }
            catch (ApiException ex)
            {
                Toast.MakeText(this, ex.Body ?? ex.Message, ToastLength.Long)?.Show();
            }
            catch (Exception ex)
            {
                Toast.MakeText(this, ex.Message, ToastLength.Long)?.Show();
            }
        }
    }
}

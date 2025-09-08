using Android.App;
using Android.Content;
using Android.OS;
using Android.Widget;
using PickMeUp.Platforms.Android.Api;
using PickMeUp.Platforms.Android.Common;
using PickMeUp.Platforms.Android.Driver.Activities;
using PickMeUp.Platforms.Android.Hitchhiker;
using PickMeUp.Platforms.Android.Hitchhiker.PlanRide;
using PickMeUp.Platforms.Android.Menu;
using PickMeUp.Shared.Storage;
using AButton = Android.Widget.Button;
using PickMeUp.Platforms.Android.Authentication;

namespace PickMeUp.Platforms.Android.RoleSelection
{
    [Activity(Label = "PickMeUp", MainLauncher = false, Theme = "@style/MainTheme")]
    public class RoleSelectionActivity : BaseMenuActivity
    {

        public ProfileApi _profileApi = new(async ct => await SecureStorage.GetAsync("auth_token"));

        protected override void OnCreate(Bundle? savedInstanceState)
        {
            base.OnCreate(savedInstanceState);
            SetContentView(Resource.Layout.role_selection_layout);

            //Check if there is a running session
            if (ActiveSession.TryGet(out var role, out var driveId, out var driverId, out var start, out var dest, out var depTs))
            {

                if (role == "driver")
                {
                    var i = new Intent(this, typeof(DriverActivity));
                    i.SetFlags(ActivityFlags.ClearTop | ActivityFlags.SingleTop);
                    if (driveId is int dId) i.PutExtra("driveId", dId);
                    if (start is string s) i.PutExtra("customStart", s);
                    if (dest is string d) i.PutExtra("destination", d);
                    if (depTs is long ts && ts > 0) i.PutExtra("departureTime", ts);
                    StartActivity(i);
                }
                else // hitchhiker
                {
                    var i = new Intent(this, typeof(HitchhikerActivity));
                    i.SetFlags(ActivityFlags.ClearTop | ActivityFlags.SingleTop);
                    if (driveId is int dId) i.PutExtra("driveId", dId);
                    if (driverId is int drvId) i.PutExtra("driverId", drvId);
                    StartActivity(i);
                }
                Finish();
                return;
            }

            var driverButton = this.FindRequiredView<AButton>(Resource.Id.driverButton, "driverButton");
            var hitchhikerButton = this.FindRequiredView<AButton>(Resource.Id.hitchhikerButton, "hitchhikerButton");

            driverButton.Click += async (s, e) =>
            {
                try
                {
                    // Use the centralized API (adds Bearer + error handling)
                    var me = await _profileApi.GetMeAsync();

                    if (me?.LicenseScanAccepted != true)
                    {
                        Toast.MakeText(this, "You must have an accepted driver's license to drive.", ToastLength.Long)?.Show();
                        return;
                    }

                    // Allowed — open Driver UI
                    StartActivity(new Intent(this, typeof(PlanDriveActivity)));
                }
                catch (ApiException ex)
                {
                    // From ProfileApi.EnsureSuccessAsync(...) — show server message if any
                    Toast.MakeText(this, ex.Body ?? "Unable to verify license status.", ToastLength.Long)?.Show();
                }
                catch (InvalidOperationException ex) when (ex.Message.Contains("Bearer token is missing"))
                {
                    // No token — send to login, or show a message
                    Toast.MakeText(this, "Please sign in again.", ToastLength.Long)?.Show();
                     StartActivity(new Intent(this, typeof(LoginActivity)));
                }
                catch (Exception ex)
                {
                    Toast.MakeText(this, $"Error: {ex.Message}", ToastLength.Short)?.Show();
                }
            };

            hitchhikerButton.Click += (s, e) =>
            {
                var i = new Intent(this, typeof(PlanRideActivity));
                StartActivity(i);
            };
        }

    }
}

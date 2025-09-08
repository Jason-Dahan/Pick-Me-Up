using Android.App;
using Android.Content;
using Android.Content.Res;
using Android.OS;
using Android.Runtime;
using Android.Views;
using Android.Widget;
using AndroidX.Core.View;
using PickMeUp.Platforms.Android.Api;
using PickMeUp.Platforms.Android.Hitchhiker.DuringRide;
using PickMeUp.Platforms.Android.Menu;
using PickMeUp.Platforms.Android.RoleSelection;
using PickMeUp.Shared.DTO;
// Aliases to avoid MAUI conflicts
using AButton = Android.Widget.Button;
using AEditText = Android.Widget.EditText;
using ARatingBar = Android.Widget.RatingBar;
using ATextView = Android.Widget.TextView;

namespace PickMeUp.Platforms.Android.Hitchhiker.AfterRide
{
    [Activity(Label = "Rate Driver", Theme = "@style/MainTheme")]
    public class HitchhikerRateDriverActivity : BaseMenuActivity
    {
        private const int PaymentReq = 2001;
        int _driverId;

        private ARatingBar _ratingBar;
        private AEditText _tipInput;
        private AButton _payTipButton;
        private AButton _submitButton;
        private ATextView _driverName;
        private AButton _skipButton;

        private decimal _tipAmount;

        private string _driverFullName = "";

        // point your base URL to your backend
        private readonly RatingsApi _ratingsRepo =
            new();

        protected override void OnCreate(Bundle? savedInstanceState)
        {
            base.OnCreate(savedInstanceState);
            SetContentView(Resource.Layout.hitchhiker_rate_driver_layout);

            // --- read intent extras ---

            _driverId = Intent.GetIntExtra("driverId", -1);
            _driverFullName = Intent.GetStringExtra("driverName") ?? "Driver";

            // --- bind views ---
            _driverName = FindViewById<ATextView>(Resource.Id.txtDriverName);
            _ratingBar = FindViewById<ARatingBar>(Resource.Id.ratingBar);
            _tipInput = FindViewById<AEditText>(Resource.Id.tipInput);
            _payTipButton = FindViewById<AButton>(Resource.Id.btnPayTip);
            _submitButton = FindViewById<AButton>(Resource.Id.btnSubmitRating);
            _skipButton = FindViewById<AButton>(Resource.Id.btnSkip);

            _driverName.Text = _driverFullName;

            // Pay Tip
            _payTipButton.Click += (s, e) =>
            {
                // parse tip
                _tipAmount = 0;
                var text = _tipInput.Text?.Trim() ?? "";
                decimal.TryParse(text, out _tipAmount);

                if (_tipAmount <= 0m)
                {
                    // No payment flow if 0 — just mark as "Paid (₪0)"
                    MarkTipPaidUI();
                    Toast.MakeText(this, "No tip entered.", ToastLength.Short).Show();
                    return;
                }

                // Launch placeholder payment page
                var intent = new Intent(this, typeof(PaymentPlaceholderActivity));
                intent.PutExtra("amount", (double)_tipAmount);
                StartActivityForResult(intent, PaymentReq);
            };

            // Submit rating (and tip value already captured)
            _submitButton.Click += async (s, e) =>
            {
                try
                {
                    var hitchStr = await SecureStorage.GetAsync("user_id");
                    if (string.IsNullOrEmpty(hitchStr))
                    {
                        Toast.MakeText(this, "You must be logged in.", ToastLength.Long).Show();
                        return;
                    }

                    var token = await SecureStorage.GetAsync("auth_token");
                    await _ratingsRepo.RateDriverAsync(_driverId,(byte)_ratingBar.Rating,token);

                    Toast.MakeText(this, "Thanks for rating!", ToastLength.Long).Show();
                    Shared.Storage.ActiveSession.Clear();

                    var i = new Intent(this, typeof(RoleSelectionActivity));
                    i.SetFlags(ActivityFlags.ClearTop | ActivityFlags.NewTask | ActivityFlags.SingleTop);
                    StartActivity(i);
                    Finish();
                }
                catch (Exception ex)
                {
                    Toast.MakeText(this, $"Error: {ex.Message}", ToastLength.Long).Show();
                }
            };

            _skipButton.Click += (s, e) =>
                {
                    var intent = new Intent(this, typeof(RoleSelectionActivity));
                    intent.SetFlags(ActivityFlags.ClearTop | ActivityFlags.NewTask);
                    StartActivity(intent);
                    Finish();
                };
        }

        protected override void OnActivityResult(int requestCode, [GeneratedEnum] Result resultCode, Intent? data)
        {
            base.OnActivityResult(requestCode, resultCode, data);
            if (requestCode == PaymentReq && resultCode == Result.Ok)
            {
                MarkTipPaidUI();
            }
        }

        private void MarkTipPaidUI()
        {
            //_tipPaid = true;
            _tipInput.Enabled = false;
            _tipInput.Focusable = false;
            _tipInput.FocusableInTouchMode = false;
            _payTipButton.Enabled = false;
            _payTipButton.Text = "Paid ✓";
            ViewCompat.SetBackgroundTintList(
                _payTipButton,
                ColorStateList.ValueOf(global::Android.Graphics.Color.ParseColor("#4CAF50"))
            );

        }
    }
}

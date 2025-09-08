using Android.App;
using Android.OS;
using Android.Widget;
using PickMeUp.Platforms.Android.Menu;
using AButton = Android.Widget.Button;
using ATextView = Android.Widget.TextView;

namespace PickMeUp.Platforms.Android.Hitchhiker.DuringRide
{

    //This is the placeholder for payments that each hitchhiker will have to make.
    [Activity(Label = "Payment", Theme = "@style/MainTheme")]
    public class PaymentPlaceholderActivity : BaseMenuActivity
    {
        protected override void OnCreate(Bundle? savedInstanceState)
        {
            base.OnCreate(savedInstanceState);
            SetContentView(Resource.Layout.payments_placeholder_layout);

            var amount = Intent.GetDoubleExtra("amount", 0.0);

            var txt = FindViewById<ATextView>(Resource.Id.txtPayAmount);
            var btn = FindViewById<AButton>(Resource.Id.btnPayNow);

            txt.Text = $"Pay ₪{amount:0.##}";

            btn.Click += (s, e) =>
            {
                Toast.MakeText(this, "Paid (placeholder)", ToastLength.Long).Show();
                SetResult(Result.Ok);
                Finish();
            };
        }
    }
}

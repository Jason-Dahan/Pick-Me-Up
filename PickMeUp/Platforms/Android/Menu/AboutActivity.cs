using Android.App;
using Android.OS;
using AndroidX.AppCompat.App;

namespace PickMeUp.Platforms.Android.Menu
{
    [Activity(Label = "About", Theme = "@style/MainTheme")]
    public class AboutActivity : AppCompatActivity
    {
        protected override void OnCreate(Bundle? savedInstanceState)
        {
            base.OnCreate(savedInstanceState);
            SetContentView(Resource.Layout.about_layout);
        }
    }
}

using Android.App;
using Android.OS;
using Android.Widget;
using Android.Content;
namespace PickMeUp.Platforms.Android.Menu
{
    [Activity(Label = "Settings", Theme = "@style/MainTheme")]
    public class SettingsActivity : BaseMenuActivity
    {
        private ISharedPreferences _prefs;
        private ISharedPreferencesEditor _editor;

        protected override void OnCreate(Bundle? savedInstanceState)
        {
            base.OnCreate(savedInstanceState);
            SetContentView(Resource.Layout.settings_layout);

            _prefs = GetSharedPreferences("AppSettings", FileCreationMode.Private);
            _editor = _prefs.Edit();

            SetupLanguageSetting();
            SetupVolumeSetting();
        }

        private void SetupLanguageSetting()
        {
            var languageSpinner = FindViewById<Spinner>(Resource.Id.languageSpinner);
            var languages = new[] { "English" }; // Add more later
            var adapter = new ArrayAdapter<string>(this, global::Android.Resource.Layout.SimpleSpinnerItem, languages);
            adapter.SetDropDownViewResource(global::Android.Resource.Layout.SimpleSpinnerDropDownItem);
            languageSpinner.Adapter = adapter;

            // Load saved language index (default 0)
            languageSpinner.SetSelection(_prefs.GetInt("LanguageIndex", 0));

            languageSpinner.ItemSelected += (s, e) =>
            {
                _editor.PutInt("LanguageIndex", e.Position);
                _editor.Apply();
            };
        }

        private void SetupVolumeSetting()
        {
            var volumeSeekBar = FindViewById<SeekBar>(Resource.Id.volumeSeekBar);
            volumeSeekBar.Progress = _prefs.GetInt("Volume", 50);

            volumeSeekBar.ProgressChanged += (s, e) =>
            {
                if (e.FromUser)
                {
                    _editor.PutInt("Volume", e.Progress);
                    _editor.Apply();
                }
            };
        }
    }
}

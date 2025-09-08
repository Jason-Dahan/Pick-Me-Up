using Android.Content;
using Android.Views;
using Android.Widget;
using AndroidX.AppCompat.App;
using PickMeUp.Platforms.Android.Authentication;

namespace PickMeUp.Platforms.Android.Menu
{
    public abstract class BaseMenuActivity : AppCompatActivity
    {
       
        public override bool OnCreateOptionsMenu(IMenu? menu)
        {
            MenuInflater.Inflate(Resource.Menu.menu_main, menu);

            // Let the child activity customize the menu
            CustomizeMenu(menu!);

            return true;
        }

        //The base menu
        public override bool OnOptionsItemSelected(IMenuItem item)
        {
            switch (item.ItemId)
            {
                case Resource.Id.menu_profile:
                    StartActivity(new Intent(this, typeof(EditProfileActivity)));
                    return true;

                case Resource.Id.menu_settings:
                    StartActivity(new Intent(this, typeof(SettingsActivity)));
                    return true;

                case Resource.Id.menu_help:
                    StartActivity(new Intent(this, typeof(HelpActivity)));
                    return true;

                case Resource.Id.menu_about:
                    StartActivity(new Intent(this, typeof(AboutActivity)));
                    return true;

                case Resource.Id.menu_logout:
                    PerformLogout();
                    return true;

                default:
                    // Let child handle extra actions
                    return HandleCustomMenuItem(item) || base.OnOptionsItemSelected(item);
            }
        }

        // Clears stored login data and redirects to login screen.
        private void PerformLogout()
        {
            // Remove both token and user ID
            SecureStorage.Remove("auth_token");
            SecureStorage.Remove("user_id");

            Toast.MakeText(this, "Logged out", ToastLength.Short)?.Show();

            // Redirect to login and clear activity stack
            var loginIntent = new Intent(this, typeof(LoginActivity));
            loginIntent.SetFlags(ActivityFlags.ClearTask | ActivityFlags.NewTask);
            StartActivity(loginIntent);
            Finish();
        }

        // Override in child classes to show/hide extra menu items.
        protected virtual void CustomizeMenu(IMenu menu) { }

        // Override in child classes to handle their own menu items.
        protected virtual bool HandleCustomMenuItem(IMenuItem item) => false;
    }
}

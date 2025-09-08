using Android.App;
using Android.OS;
using Android.Text;
using Android.Widget;
using AndroidX.AppCompat.App;

namespace PickMeUp.Platforms.Android.Menu
{
    [Activity(Label = "Help", Theme = "@style/MainTheme")]
    public class HelpActivity : AppCompatActivity
    {
        protected override void OnCreate(Bundle? savedInstanceState)
        {
            base.OnCreate(savedInstanceState);
            SetContentView(Resource.Layout.help_layout);

            var helpText = FindViewById<TextView>(Resource.Id.helpText);

            // Use HTML formatting for professional look
            string content = @"
<b>Welcome to PickMeUp</b><br>
PickMeUp connects drivers with hitchhikers in real time. Whether you’re driving or looking for a ride, this guide will help you get started.<br><br>

<b>Choosing Your Role</b><br>
• <b>Driver</b> (must have uploaded a verified driver’s license and added a vehicle) – Create a drive plan and pick up hitchhikers along your route.<br>
• <b>Hitchhiker</b> – Search for available rides and request to join.<br><br>

<b>For Drivers</b><br>
1. <b>Plan a Drive</b> – Select starting point, destination, date/time, seats, and optional toll.<br>
2. <b>Navigation</b> – Follow the on‑screen navigation after starting the drive.<br>
3. <b>Requests</b> – Receive requests until the drive starts, then no more can be sent.<br>
4. <b>During the Drive</b> – Wait for each hitchhiker to confirm arrival and pay the toll (if any) before moving. You’ll get a notification when done.<br>
5. <b>Chat</b> – Use Messages to communicate with passengers.<br><br>

<b>For Hitchhikers</b><br>
1. <b>Search for a Ride</b> – Enter origin, destination, and date/time.<br>
2. <b>Select a Ride</b> – Review driver info, vehicle details, and ETA.<br>
3. <b>Send Request</b> – Wait for driver approval.<br>
4. <b>Join the Drive</b> – Once approved, chat with driver and track their location.<br>
5. <b>Before Departure</b> – Confirm arrival and pay toll (if requested) before departure.<br><br>

<b>Messages</b><br>
• View chats from the Messages menu.<br>
• Keep communication polite and ride‑related.<br><br>

<b>Safety Tips</b><br>
• You can alert authorities during a drive if an issue occurs – this sends details to police.<br>
• Fake reports will be punished.<br>
• Follow public safety best practices.<br><br>

<b>Strike System</b><br>
• Strikes given for no‑shows, bad behavior, fake reports, or cancelling within 30 minutes.<br>
• 3 strikes = temporary ban (increasing with each offense).<br>
• A strike is removed if: no strikes for 30 days, or driver cancels more than 30 minutes before departure.<br><br>

<b>Ratings & Tips</b><br>
• At the end of the drive, hitchhikers can rate and tip the driver.<br>
• Drivers can also rate hitchhikers.<br><br>

<b>Support</b><br>
Contact: <i>support@pickmeup.com</i>
";

            // Set styled text
            helpText.SetText(Html.FromHtml(content, FromHtmlOptions.ModeLegacy), TextView.BufferType.Spannable);
        }
    }
}

using Android.App;
using Android.Content;
using Android.OS;
using Android.Views;
using Android.Widget;
using Button = Android.Widget.Button;
using PickMeUp.Shared.DTO;
using View = Android.Views.View;
using PickMeUp.Platforms.Android.RoleSelection;
using PickMeUp.Platforms.Android.Api;
using PickMeUp.Platforms.Android.Net;

namespace PickMeUp.Platforms.Android.Driver.Activities
{
    [Activity(Label = "Rate Passengers")]
    public class RatePassengersActivity : Activity
    {
        private LinearLayout? _passengerListLayout;
        private RatingsApi _ratingsRepo = new();
        private readonly List<(int PassengerId, View Row)> _rows = new();
        private int _driveId;
        private DrivesApi _driveService;


        protected override async void OnCreate(Bundle? savedInstanceState)
        {
            base.OnCreate(savedInstanceState);
            SetContentView(Resource.Layout.rate_passengers_layout);

            // Views
            _passengerListLayout = FindViewById<LinearLayout>(Resource.Id.passengerListLayout);
            var skipButton = FindViewById<Button>(Resource.Id.skipButton);
            var submitButton = FindViewById<Button>(Resource.Id.submitButton);

            // Repo (HTTP client to your backend)
            // NOTE: change base URL if needed (emulator loopback is 10.0.2.2)

            // Buttons
            skipButton.Click += (s, e) => FinishAndGoHome();
            submitButton.Click += async (s, e) => await SubmitAsync();

            // Drive id from intent
            var driveId = Intent.GetIntExtra("driveId", -1);
            if (driveId <= 0)
            {
                Toast.MakeText(this, "Missing driveId", ToastLength.Short).Show();
                return;
            }
            _driveId = Intent.GetIntExtra("driveId", -1);
            if (_driveId <= 0)
            {
                Toast.MakeText(this, "Missing driveId", ToastLength.Short).Show();
                return;
            }

            // init DriveService + bearer
            _driveService = new DrivesApi();
            var token = await SecureStorage.GetAsync("auth_token"); // use your actual key
            if (!string.IsNullOrWhiteSpace(token))
                _driveService.SetBearerToken(token);


            // Load passengers to rate
            try
            {
                var passengers = await _ratingsRepo.GetPassengersForRatingAsync(driveId);

                if (passengers == null || passengers.Count == 0)
                {
                    Toast.MakeText(this, "No passengers to rate.", ToastLength.Short).Show();
                    return;
                }

                foreach (var p in passengers)
                {
                    // This method should inflate passenger_rating_item, load image with Glide,
                    // and add (p.PassengerId, rowView) to _rows so SubmitAsync can read ratings.
                    AddPassengerRow(p);
                }
            }
            catch (Exception ex)
            {
                Toast.MakeText(this, $"Error loading passengers: {ex.Message}", ToastLength.Long).Show();
            }
        }

        //The row for each passenger with the name and picture
        private void AddPassengerRow(PassengerForRatingDto passenger)
        {
            var view = LayoutInflater.Inflate(Resource.Layout.passenger_rating_item, _passengerListLayout, false);

            view.FindViewById<TextView>(Resource.Id.passengerName).Text = passenger.FullName;
            var imageView = view.FindViewById<ImageView>(Resource.Id.passengerImage);

            Bumptech.Glide.Glide.With(this)
                .Load(passenger.ProfilePhotoUrl ?? "")
                .Placeholder(Resource.Drawable.ic_profile_placeholder)
                .Error(Resource.Drawable.ic_profile_placeholder)
                .Into(imageView);

            _rows.Add((passenger.UserId, view));
            _passengerListLayout.AddView(view);
        }

        //Adds each rating given for each passenger and adds it to their average.
        private async Task SubmitAsync()
        {
            try
            {
                var ratings = new List<RatingDto>();

                foreach (var (passengerId, row) in _rows)
                {
                    var ratingBar = row.FindViewById<RatingBar>(Resource.Id.passengerRating);
                    if (ratingBar != null)
                    {
                        ratings.Add(new RatingDto
                        {
                            ReceiverId = passengerId,
                            Rating = (byte)ratingBar.Rating
                        });
                    }
                }

                if (ratings.Count == 0)
                {
                    Toast.MakeText(this, "No ratings to submit.", ToastLength.Short).Show();
                    return;
                }
                var token = await Microsoft.Maui.Storage.SecureStorage.GetAsync("auth_token");

                await _ratingsRepo.RatePassengersAsync(ratings,token);

                Toast.MakeText(this, "Ratings submitted!", ToastLength.Short).Show();
                FinishAndGoHome();
            }
            catch (Exception ex)
            {
                Toast.MakeText(this, $"Error submitting ratings: {ex.Message}", ToastLength.Long).Show();
            }
        }


        private async void FinishAndGoHome()
        {
            var intent = new Intent(this, typeof(RoleSelectionActivity));
            intent.SetFlags(ActivityFlags.ClearTop | ActivityFlags.NewTask);
            StartActivity(intent);
            Finish();
        }
    }
}

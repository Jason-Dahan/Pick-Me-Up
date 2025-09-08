using System.Globalization;
using Android.Content;
using PickMeUp.Platforms.Android.Driver.Activities;

namespace PickMeUp.Platforms.Android.Driver.Intents
{
    /*
     Creates an intent for a drive, storing important info about it.
     This uses the Builder Design Pattern.
     */
    public sealed class DriveIntentBuilder
    {
        private readonly Context _context;
        private string _destination;
        private string _customStart;
        private DateTime _departureTime;
        private int _seats = 1;
        private decimal _toll = 0;
        private double? _originLat;
        private double? _originLng;
        private int? _driveId;


        /// Create a new builder bound to an Android Context.
        public DriveIntentBuilder(Context context)
        {
            _context = context ?? throw new ArgumentNullException(nameof(context));
        }

        public DriveIntentBuilder SetDestination(string destination)
        {
            _destination = destination?.Trim();
            return this;
        }

        public DriveIntentBuilder SetCustomStart(string start)
        {
            _customStart = start?.Trim();
            return this;
        }

        public DriveIntentBuilder SetDepartureTime(DateTime time)
        {
            if (time < DateTime.Now) 
                throw new ArgumentOutOfRangeException(nameof(time), "Must not be in the past.");
            _departureTime = time;
            return this;
        }

        public DriveIntentBuilder SetSeats(int seats)
        {
            if (seats < 1) 
                throw new ArgumentOutOfRangeException(nameof(seats), "Seats must be >= 1.");
            _seats = seats;
            return this;
        }

        public DriveIntentBuilder SetToll(decimal toll)
        {
            if (toll < 0) 
                throw new ArgumentOutOfRangeException(nameof(toll), "Toll must be >= 0.");
            _toll = toll;
            return this;
        }

        public DriveIntentBuilder SetOrigin(double lat, double lng)
        {
            if (lat is < -90 or > 90) 
                throw new ArgumentOutOfRangeException(nameof(lat), "Latitude must be in [-90, 90].");
            if (lng is < -180 or > 180) 
                throw new ArgumentOutOfRangeException(nameof(lng), "Longitude must be in [-180, 180].");
            _originLat = lat;
            _originLng = lng;
            return this;
        }

        public DriveIntentBuilder SetDriveId(int driveId)
        {
            if (driveId <= 0)
                throw new ArgumentOutOfRangeException(nameof(driveId), "DriveId must be > 0.");
            _driveId = driveId;
            return this;
        }

        public Intent Build()
        {
            if (string.IsNullOrWhiteSpace(_destination))
                throw new InvalidOperationException("Destination is required. Call SetDestination().");

                bool hasCustomStart = !string.IsNullOrWhiteSpace(_customStart);
                bool hasCoordOrigin = _originLat.HasValue && _originLng.HasValue;
                if (!(hasCustomStart || hasCoordOrigin))
                {
                    throw new InvalidOperationException(
                        "When UseCurrentLocation is false, you must provide either SetCustomStart(...) or SetOrigin(lat, lng).");
                }

            long departureUnix = new DateTimeOffset(_departureTime).ToUnixTimeSeconds(); //These need to be converted
            string tollStr = _toll.ToString(CultureInfo.InvariantCulture);


            var intent = new Intent(_context, typeof(DriverActivity));
            intent.PutExtra("destination", _destination);
            intent.PutExtra("customStart", _customStart);
            intent.PutExtra("departureTime", departureUnix);
            intent.PutExtra("seats", _seats);
            intent.PutExtra("toll", tollStr);
            intent.PutExtra("originLat", _originLat.Value); 
            intent.PutExtra("originLng", _originLng.Value);
            intent.PutExtra("driveId", _driveId.Value);

            return intent;
        }

        /* Drive intent can be created like this:
         var intent = new DriveIntentBuilder(context)
        .SetDestination(destination)
        .SetCustomStart(start)                
        .SetDepartureTime(departureTime)      
        .SetSeats(seats)
        .SetToll(toll)
        .SetOrigin(originLat, originLng)      
        .SetDriveId(driveId)                  
        .Build();
         */
    }
}

using Android.Gms.Common.Apis;
using PickMeUp.Platforms.Android.Api;
using PickMeUp.Platforms.Android.GoogleServices;
using GoogleApi = PickMeUp.Platforms.Android.Api.GoogleApi;

namespace PickMeUp.Platforms.Android.Driver
{
    /*
     Using the Chain of Responsibility design pattern to validate the drive parameters.
     */
    public class DrivePlanValidator
    {
        public async Task<ValidationResult> ValidateInputsAsync(
            string start, string destination, DateTime selectedDate,
            string seatsStr, string tollStr,
            GoogleApi mapsService)
        {
            var ctx = new ValidationContext
            {
                StartInput = start,
                Destination = destination,
                SelectedDate = selectedDate,
                SeatsText = seatsStr,
                TollText = tollStr,
                MapsService = mapsService
            };

            var chain = new StartHandler();
            chain
                .SetNext(new SeatsHandler())
                .SetNext(new TollHandler())
                .SetNext(new DestinationHandler())
                .SetNext(new DateHandler());

            return await chain.HandleAsync(ctx);
        }
    }
}

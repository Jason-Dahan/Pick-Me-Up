using Android.Content;
using Android.Views;
using AndroidX.RecyclerView.Widget;
using Bumptech.Glide;
using PickMeUp.Shared.DTO;

namespace PickMeUp.Platforms.Android.Hitchhiker.PlanRide
{

    //This class is a bridge between the list of drives and the UI components.
    public class RideResultsAdapter : RecyclerView.Adapter
    {
        private List<DriveDto> _items;
        private readonly Context _context;

        public RideResultsAdapter(Context context, List<DriveDto> items)
        {
            _context = context;
            _items = items;
        }

        public override int ItemCount => _items.Count;

        public Func<DriveDto, Task>? OnItemClick { get; set; }

        //Creates a RideViewHolder and binds each drive as an item(row) in the holder
        public override void OnBindViewHolder(RecyclerView.ViewHolder holder, int position)
        {
            var vh = (RideViewHolder)holder;
            var drive = _items[position];

            // Adds the profile photo
            var photo = drive.DriverProfilePhotoUrl;
            if (!string.IsNullOrWhiteSpace(photo))
            {
                Glide.With(vh.ItemView.Context!)
                     .Load(photo)
                     .Placeholder(Resource.Drawable.ic_profile_placeholder)
                     .Error(Resource.Drawable.ic_profile_placeholder)
                     .Into(vh.DriverPhoto);
            }
            else //Photo url is null
            {
                vh.DriverPhoto.SetImageResource(Resource.Drawable.ic_profile_placeholder);
            }

            // Bind text fields
            vh.DriverName.Text = drive.DriverFullName;
            vh.DriverRating.Text = $"⭐ {drive.DriverRating:F1}({drive.DriverRatingCount})";
            vh.VehicleDetails.Text =
                $"{drive.VehicleColor} {drive.VehicleMake} {drive.VehicleModel} - {drive.VehicleLicensePlate}";
            vh.TollEta.Text = $"Toll ₪{drive.Toll:F2} • Leaving at: {drive.DepartureTimeUtc}";
            vh.ItemView.Click -= vh.ClickHandler!;
            vh.ClickHandler = async (s, e) =>
            {
                if (OnItemClick != null)
                    await OnItemClick(drive);
            };
            vh.ItemView.Click += vh.ClickHandler!;
        }

        //Creates the row
        public override RecyclerView.ViewHolder OnCreateViewHolder(ViewGroup parent, int viewType)
        {
            var view = LayoutInflater.From(parent.Context!)
                .Inflate(Resource.Layout.ride_result_item, parent, false);
            return new RideViewHolder(view);
        }

        //Refreshes data
        public void Update(List<DriveDto> items)
        {
            _items = items;
            NotifyDataSetChanged();
        }
    }
}

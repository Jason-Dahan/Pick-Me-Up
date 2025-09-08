using Android.Widget;
using AndroidX.RecyclerView.Widget;
using PickMeUp.Platforms.Android.Common;
using View = Android.Views.View;

namespace PickMeUp.Platforms.Android.Hitchhiker.PlanRide
{
    public sealed class RideViewHolder : RecyclerView.ViewHolder
    {
        public ImageView DriverPhoto { get; }
        public TextView DriverName { get; }
        public TextView DriverRating { get; }
        public TextView VehicleDetails { get; }
        public TextView TollEta { get; }

        public EventHandler? ClickHandler;

        public RideViewHolder(View itemView) : base(itemView)
        {
            ArgumentNullException.ThrowIfNull(itemView);

            DriverPhoto = itemView.FindRequiredView<ImageView>(Resource.Id.imgDriverPhoto, nameof(DriverPhoto));
            DriverName = itemView.FindRequiredView<TextView>(Resource.Id.txtDriverName, nameof(DriverName));
            DriverRating = itemView.FindRequiredView<TextView>(Resource.Id.txtDriverRating, nameof(DriverRating));
            VehicleDetails = itemView.FindRequiredView<TextView>(Resource.Id.txtVehicleDetails, nameof(VehicleDetails));
            TollEta = itemView.FindRequiredView<TextView>(Resource.Id.txtTollEta, nameof(TollEta));
        }
    }
}

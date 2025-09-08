using Android.Content;
using Android.Views;
using Android.Widget;
using PickMeUp.Shared.DTO;
using Button = Android.Widget.Button;
using View = Android.Views.View;
namespace PickMeUp.Platforms.Android.Menu
{
    //This class is a bridge between the list of vehicles and the UI component that displays it.
    public class VehicleAdapter : BaseAdapter<VehicleDto>
    {
        private readonly Context _context;
        private readonly List<VehicleDto> _vehicles;
        private readonly Action<VehicleDto> _onDelete;

        public VehicleAdapter(Context context, List<VehicleDto> vehicles, Action<VehicleDto> onDelete)
        {
            _context = context;
            _vehicles = vehicles;
            _onDelete = onDelete;
        }

        public override VehicleDto this[int position] => _vehicles[position];
        public override int Count => _vehicles.Count;
        public override long GetItemId(int position) => position;

        public override View GetView(int position, View? convertView, ViewGroup? parent)
        {
            var view = convertView ?? LayoutInflater.From(_context)!
                .Inflate(Resource.Layout.vehicle_list_item, parent, false);

            var vehicleText = view!.FindViewById<TextView>(Resource.Id.vehicleText);
            var deleteButton = view.FindViewById<Button>(Resource.Id.deleteButton);

            var vehicle = _vehicles[position];
            vehicleText!.Text = $"{vehicle.Make} {vehicle.Model} ({vehicle.LicensePlate})";

            deleteButton!.Click -= null;
            deleteButton!.Click += (s, e) => _onDelete?.Invoke(vehicle);

            return view;
        }
    }
}

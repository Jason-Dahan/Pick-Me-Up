using AndroidX.RecyclerView.Widget;
using PickMeUp.Shared.Models;

namespace PickMeUp.Platforms.Android.Driver.Adapters
{
    public class HitchhikerStatusAdapter : RecyclerView.Adapter
    {
        private readonly List<PassengerOnRoute> _items;
        private readonly Func<PassengerOnRoute, Task> _onShowed;
        private readonly Func<PassengerOnRoute, Task> _onNoShow;

        public HitchhikerStatusAdapter(
            List<PassengerOnRoute> items,
            Func<PassengerOnRoute, Task> onShowed,
            Func<PassengerOnRoute, Task> onNoShow)
        {
            _items = items;
            _onShowed = onShowed;
            _onNoShow = onNoShow;
        }

        public override int ItemCount => _items.Count;
        public override long GetItemId(int position) => _items[position].HitchhikerUserId;

        public override RecyclerView.ViewHolder OnCreateViewHolder(
            global::Android.Views.ViewGroup parent, int viewType)
        {
            var v = global::Android.Views.LayoutInflater
                        .From(parent.Context)
                        .Inflate(Resource.Layout.item_hitch_status, parent, false);

            return new HitchhikerStatusViewHolder(v, _onShowed, _onNoShow);
        }

        public override void OnBindViewHolder(RecyclerView.ViewHolder holder, int position)
        {
            ((HitchhikerStatusViewHolder)holder).Bind(_items[position]);
        }

        
    }
}

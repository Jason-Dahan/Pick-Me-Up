using System;
using System.Threading.Tasks;
using AndroidX.RecyclerView.Widget;
using PickMeUp.Shared.Models;

namespace PickMeUp.Platforms.Android.Driver.Adapters
{
    public sealed class HitchhikerStatusViewHolder : RecyclerView.ViewHolder
    {
        private readonly global::Android.Widget.TextView _name;
        private readonly global::Android.Widget.TextView _meta;
        private readonly global::Android.Widget.Button _btnShowed;
        private readonly global::Android.Widget.Button _btnNoShow;

        private PassengerOnRoute? _bound;
        private readonly Func<PassengerOnRoute, Task> _onShowed;
        private readonly Func<PassengerOnRoute, Task> _onNoShow;

        public HitchhikerStatusViewHolder(
            global::Android.Views.View itemView,
            Func<PassengerOnRoute, Task> onShowed,
            Func<PassengerOnRoute, Task> onNoShow)
            : base(itemView)
        {
            _onShowed = onShowed;
            _onNoShow = onNoShow;

            _name = itemView.FindViewById<global::Android.Widget.TextView>(Resource.Id.txtName)!;
            _meta = itemView.FindViewById<global::Android.Widget.TextView>(Resource.Id.txtMeta)!;
            _btnShowed = itemView.FindViewById<global::Android.Widget.Button>(Resource.Id.btnShowed)!;
            _btnNoShow = itemView.FindViewById<global::Android.Widget.Button>(Resource.Id.btnNoShow)!;

            _btnShowed.Click += async (s, e) =>
            {
                if (_bound == null) return;
                await _onShowed(_bound);
                UpdateButtons();
            };
            _btnNoShow.Click += async (s, e) =>
            {
                if (_bound == null) return;
                await _onNoShow(_bound);
                UpdateButtons();
            };
        }

        public void Bind(PassengerOnRoute p)
        {
            _bound = p;
            _name.Text = $"{p.FullName}  (⭐ {p.Rating:0.0})";
            _meta.Text = $"From: {p.Origin ?? "-"}    To: {p.Destination ?? "-"}";
            UpdateButtons();
        }

        private void UpdateButtons()
        {
            if (_bound?.ShowStatus == true)
            {
                _btnShowed.Enabled = false;
                _btnNoShow.Visibility = global::Android.Views.ViewStates.Gone;
                _btnShowed.SetBackgroundColor(global::Android.Graphics.Color.ParseColor("#4CAF50"));
            }
            else if (_bound?.ShowStatus == false)
            {
                _btnNoShow.Enabled = false;
                _btnShowed.Visibility = global::Android.Views.ViewStates.Gone;
                _btnNoShow.SetBackgroundColor(global::Android.Graphics.Color.ParseColor("#F44336"));
            }
            else
            {
                _btnShowed.Enabled = true;
                _btnNoShow.Enabled = true;
                _btnShowed.Visibility = global::Android.Views.ViewStates.Visible;
                _btnNoShow.Visibility = global::Android.Views.ViewStates.Visible;
                _btnShowed.SetBackgroundColor(global::Android.Graphics.Color.ParseColor("#DDDDDD"));
                _btnNoShow.SetBackgroundColor(global::Android.Graphics.Color.ParseColor("#DDDDDD"));
            }
        }
    }
}

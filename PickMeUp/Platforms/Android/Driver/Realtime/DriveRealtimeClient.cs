using Microsoft.AspNetCore.SignalR.Client;
using PickMeUp.Platforms.Android.Driver.Interfaces;
using PickMeUp.Shared.DTO;

namespace PickMeUp.Platforms.Android.Driver.Realtime
{
    public class DriveRealtimeClient : IDriveRealtimeClient
    {
        private readonly HubConnection _hub;
        public event Action<RideReqDTO> RideRequestReceived;
        public event Action<int, int> RidePaid;
        public event Action<int, int, string> HitchhikerCancelledRide;
        public event Action<int, int> HitchhikerMarkedDriverNoShow;

        public DriveRealtimeClient(string baseUrl)
        {
            _hub = new HubConnectionBuilder()
                .WithUrl($"{baseUrl.TrimEnd('/')}/hubs/ride")
                .WithAutomaticReconnect()
                .Build();

            // Register handlers once
            _hub.On<RideReqDTO>("RideRequestReceived", r => RideRequestReceived?.Invoke(r));
            _hub.On<int, int>("RidePaid", (hId, dId) => RidePaid?.Invoke(hId, dId));
            _hub.On<int, int, string>("HitchhikerCancelledRide", (dId, hId, name) =>
                HitchhikerCancelledRide?.Invoke(dId, hId, name));
            _hub.On<int, int>("HitchhikerMarkedDriverNoShow", (dId, hId) =>
                HitchhikerMarkedDriverNoShow?.Invoke(dId, hId));

            _hub.Reconnected += async _ =>
            {
                // caller will re-register below, but keep this in case you want automatic rejoin
                await Task.CompletedTask;
            };
        }

        public HubConnectionState State => _hub.State;

        public async Task ConnectAsync(int driveId, int driverUserId, CancellationToken ct = default)
        {
            if (_hub.State != HubConnectionState.Connected)
                await _hub.StartAsync(ct);

            await _hub.InvokeAsync("RegisterUser", driverUserId, ct);
            await JoinDriveGroupAsync(driveId, ct);
        }

        public Task JoinDriveGroupAsync(int driveId, CancellationToken ct = default) =>
            _hub.InvokeAsync("JoinDriveGroup", driveId, ct);

        public Task StopAsync() => _hub.StopAsync();

        public async ValueTask DisposeAsync()
        {
            try { await _hub.StopAsync(); } catch { }
            try { await _hub.DisposeAsync(); } catch { }
        }

        public Task NotifyDriveCancelledAsync(int driveId) =>
    _hub.InvokeAsync("DriverCancelDrive", driveId);

        public Task UpdateDriverLocationAsync(double lat, double lng, int driveId, CancellationToken ct = default) =>
    _hub.InvokeAsync("UpdateDriverLocation", lat, lng, driveId, ct);

        public Task RespondToRideRequestAsync(int hitchhikerUserId, int driveId, bool accept, CancellationToken ct = default) =>
            _hub.InvokeAsync("RespondToRideRequest", hitchhikerUserId, driveId, accept, ct);

        public Task ReportHitchhikerNoShowAsync(int driveId, int hitchhikerUserId, CancellationToken ct = default) =>
            _hub.InvokeAsync("ReportHitchhikerNoShow", driveId, hitchhikerUserId, ct);

    }

}

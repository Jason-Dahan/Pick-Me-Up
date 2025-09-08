using Microsoft.AspNetCore.SignalR.Client;
using PickMeUp.Shared.DTO;

namespace PickMeUp.Platforms.Android.Driver.Interfaces
{
    public interface IDriveRealtimeClient : IAsyncDisposable
    {
        Task ConnectAsync(int driveId, int driverUserId, CancellationToken ct = default);
        Task JoinDriveGroupAsync(int driveId, CancellationToken ct = default);

        // NEW commands the Activity needs:
        Task UpdateDriverLocationAsync(double lat, double lng, int driveId, CancellationToken ct = default);
        Task RespondToRideRequestAsync(int hitchhikerUserId, int driveId, bool accept, CancellationToken ct = default);
        Task ReportHitchhikerNoShowAsync(int driveId, int hitchhikerUserId, CancellationToken ct = default);

        Task NotifyDriveCancelledAsync(int driveId);

        event Action<RideReqDTO> RideRequestReceived;
        event Action<int, int> RidePaid;
        event Action<int, int, string> HitchhikerCancelledRide;
        event Action<int, int> HitchhikerMarkedDriverNoShow;

        Task StopAsync();
    }


}

namespace PickMeUp.Shared.Storage
{
    public static class ActiveSession
    {
        private const string KeyRole = "active_role";
        private const string KeyDrive = "active_drive_id";
        private const string KeyDrvId = "active_driver_id";
        private const string KeyStart = "active_start";
        private const string KeyDest = "active_dest";
        private const string KeyDepTs = "active_departure_ts";

        public static void SaveDriver(int driveId, string? start = null, string? dest = null, long? departureTs = null)
        {
            Preferences.Set(KeyRole, "driver");
            Preferences.Set(KeyDrive, driveId);
            if (!string.IsNullOrWhiteSpace(start))
                Preferences.Set(KeyStart, start);
            else
                Preferences.Remove(KeyStart);
            if (!string.IsNullOrWhiteSpace(dest))
                Preferences.Set(KeyDest, dest);
            else
                Preferences.Remove(KeyDest);
            if (departureTs.HasValue)
                Preferences.Set(KeyDepTs, departureTs.Value);
            else
                Preferences.Remove(KeyDepTs);
        }

        public static void SaveHitchhiker(int driveId, int driverId)
        {
            Preferences.Set(KeyRole, "hitchhiker");
            Preferences.Set(KeyDrive, driveId);
            Preferences.Set(KeyDrvId, driverId);
        }

        public static bool TryGet(out string role, out int driveId, out int driverId,
                                  out string? start, out string? dest, out long? departureTs)
        {
            role = Preferences.Get(KeyRole, "");
            driveId = Preferences.Get(KeyDrive, -1);
            driverId = Preferences.Get(KeyDrvId, -1);
            start = Preferences.ContainsKey(KeyStart) ? Preferences.Get(KeyStart, "") : null;
            dest = Preferences.ContainsKey(KeyDest) ? Preferences.Get(KeyDest, "") : null;
            departureTs = Preferences.ContainsKey(KeyDepTs) ? Preferences.Get(KeyDepTs, 0L) : (long?)null;

            return !string.IsNullOrEmpty(role) && driveId > 0;
        }

        public static void Clear()
        {
            Preferences.Remove(KeyRole);
            Preferences.Remove(KeyDrive);
            Preferences.Remove(KeyDrvId);
            Preferences.Remove(KeyStart);
            Preferences.Remove(KeyDest);
            Preferences.Remove(KeyDepTs);
        }
    }
}

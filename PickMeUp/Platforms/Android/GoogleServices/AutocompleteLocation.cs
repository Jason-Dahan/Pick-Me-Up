using Android.Content;
using Android.Widget;
using PickMeUp.Platforms.Android.Api;
using PickMeUp.Shared.DTO;
using Timer = System.Timers.Timer;

public sealed class AutocompleteLocation
{
    private readonly Context _context;
    private readonly GoogleApi _api;

    // per-textView state
    private readonly Dictionary<AutoCompleteTextView, FieldState> _state = new();

    private sealed class FieldState
    {
        public string? SessionToken;
        public DateTime LastInputUtc;
        public Timer? Debounce;
        public ArrayAdapter<string>? Adapter;

        public List<PlacePredictionDto> Predictions = new();

        public bool SuppressTextChanged;
        public string? LastQuerySent; 
        public CancellationTokenSource? InFlightCts;
        public Action<double, double, string>? OnPlaceResolved;
        public string? LastCommittedText;
        public int? SavedThreshold;
    }

    private static readonly TimeSpan SessionTimeout = TimeSpan.FromMinutes(3);

    public AutocompleteLocation(Context context, GoogleApi api)
    {
        _context = context;
        _api = api;
    }

    // Attach autocomplete to an AutoCompleteTextView.
    // - requireNonEmpty: don't query on empty strings
    // - onPlaceResolved: callback (lat,lng,address) when user picks a suggestion
    public void AttachTo(AutoCompleteTextView textView, bool requireNonEmpty = true,
                         Action<double, double, string>? onPlaceResolved = null)
    {
        if (_state.ContainsKey(textView)) return;

        textView.Threshold = 1;

        var st = new FieldState
        {
            SessionToken = null,
            LastInputUtc = DateTime.UtcNow,
            Debounce = new Timer(400) { AutoReset = false },
            Adapter = new ArrayAdapter<string>(_context, global::Android.Resource.Layout.SimpleDropDownItem1Line, new List<string>()),
            OnPlaceResolved = onPlaceResolved
        };

        _state[textView] = st;
        textView.Adapter = st.Adapter;

        textView.FocusChange += (s, e) =>
        {
            if (e.HasFocus)
            {
                BeginSession(st);
            }
            else
            {
                // cancel pending
                st.InFlightCts?.Cancel();
                st.InFlightCts?.Dispose();
                st.InFlightCts = null;

                EndSession(st);
            }
        };


        // Debounce elapsed: run one query, cancel previous
        st.Debounce.Elapsed += async (_, __) =>
        {
            var query = (textView.Text ?? string.Empty).Trim();

            if (st.SuppressTextChanged) return;
            if (requireNonEmpty && string.IsNullOrWhiteSpace(query))
            {
                // clear dropdown when empty
                textView.Post(() =>
                {
                    st.Adapter!.Clear();
                    st.Adapter.NotifyDataSetChanged();
                    if (textView.IsPopupShowing) textView.DismissDropDown();
                });
                return;
            }

            // don't resend identical query
            if (string.Equals(query, st.LastQuerySent, StringComparison.Ordinal)) return;

            MaybeRenewSession(st);

            // cancel previous in-flight
            st.InFlightCts?.Cancel();
            st.InFlightCts?.Dispose();
            st.InFlightCts = new CancellationTokenSource();
            var ct = st.InFlightCts.Token;

            try
            {
                // mark the query we are about to send
                st.LastQuerySent = query;

                var preds = await _api.AutocompleteAsync(query, st.SessionToken, ct);
                if (ct.IsCancellationRequested) return;

                // ignore stale results that don't match latest query
                if (!string.Equals(st.LastQuerySent, query, StringComparison.Ordinal))
                    return;

                st.Predictions = preds ?? new List<PlacePredictionDto>();
                var items = st.Predictions.Select(p => p.Description).ToList();

                textView.Post(() =>
                {
                    st.Adapter!.Clear();
                    foreach (var d in items) st.Adapter.Add(d);
                    st.Adapter.NotifyDataSetChanged();

                    if (items.Count > 0 && !textView.IsPopupShowing) textView.ShowDropDown();
                    if (items.Count == 0 && textView.IsPopupShowing) textView.DismissDropDown();
                });
            }
            catch (OperationCanceledException) {}
            catch (Exception)
            { 
            }
        };

        // TextChanged: schedule
        textView.TextChanged += (s, e) =>
        {
            if (st.SuppressTextChanged) return;

            // Don’t refire queries if the text equals what we just committed
            var current = (textView.Text ?? string.Empty).Trim();
            if (string.Equals(current, st.LastCommittedText, StringComparison.Ordinal))
                return;

            st.LastInputUtc = DateTime.UtcNow;
            st.Debounce!.Stop();
            st.Debounce.Start();
        };

        // Selection: resolve details with SAME token, update Text, then fully close dropdown + focus
        textView.ItemClick += async (s, e) =>
        {
            // get clicked description safely from current adapter
            var clickedDescription = st.Adapter?.GetItem(e.Position);
            if (string.IsNullOrWhiteSpace(clickedDescription)) return;

            // match to prediction by description (fallback to index)
            var sel = st.Predictions.FirstOrDefault(p =>
                            string.Equals(p.Description, clickedDescription, StringComparison.Ordinal))
                      ?? (e.Position >= 0 && e.Position < st.Predictions.Count
                            ? st.Predictions[e.Position]
                            : null);
            if (sel == null) return;

            // stop any in-flight autocomplete requests before fetching details
            st.InFlightCts?.Cancel();
            st.InFlightCts?.Dispose();
            st.InFlightCts = null;

            var details = await _api.GetPlaceDetailsAsync(sel.PlaceId, st.SessionToken);
            if (details == null) return;

            st.SuppressTextChanged = true;
            try
            {
                textView.Post(() =>
                {
                    // Temporarily disable filtering so setText doesn't reopen dropdown
                    st.SavedThreshold = textView.Threshold;
                    textView.Threshold = int.MaxValue;

                    // Apply the chosen address
                    var addr = (details.Address ?? string.Empty).Trim();
                    textView.Text = addr;
                    textView.SetSelection(textView.Text?.Length ?? 0);
                    st.LastCommittedText = addr;

                    // Clear suggestions so there's nothing to show
                    st.Adapter!.Clear();
                    st.Adapter.NotifyDataSetChanged();

                    // Dismiss the popup now and on the next loop (covers racey cases)
                    textView.DismissDropDown();
                    textView.Post(() => textView.DismissDropDown());

                    // Hide keyboard & remove focus to stop further filtering
                    textView.ClearFocus();
                    var imm = (Android.Views.InputMethods.InputMethodManager?)textView.Context
                        .GetSystemService(Android.Content.Context.InputMethodService);
                    imm?.HideSoftInputFromWindow(textView.WindowToken, 0);

                    // Restore threshold AFTER everything is quiet
                    textView.Threshold = st.SavedThreshold ?? 1;
                    st.SavedThreshold = null;
                });

                //callback
                st.OnPlaceResolved?.Invoke(details.Latitude, details.Longitude, details.Address);
            }
            finally
            {
                st.SuppressTextChanged = false;
                EndSession(st);
            }
        };



    }

    // ----- helpers -----
    private static void BeginSession(FieldState st)
    {
        st.SessionToken ??= Guid.NewGuid().ToString();
        st.LastInputUtc = DateTime.UtcNow;
    }

    private static void MaybeRenewSession(FieldState st)
    {
        if (st.SessionToken == null || DateTime.UtcNow - st.LastInputUtc > SessionTimeout)
            st.SessionToken = Guid.NewGuid().ToString();
    }

    private static void EndSession(FieldState st)
    {
        st.SessionToken = null;
        st.LastQuerySent = null;
    }
}

using System.Diagnostics.CodeAnalysis;
using Android.App;
using View = Android.Views.View;

namespace PickMeUp.Platforms.Android.Common
{
    public static class ViewFinders
    {
        [return: NotNull]
        public static T FindRequiredView<T>(this Activity activity, int id, string? name = null)
            where T : View
        {
            var v = activity.FindViewById<T>(id);
            if (v == null)
            {
                var entry = TryEntryName(activity, id, name);
                throw new InvalidOperationException(
                    $"Missing view '{entry}' (id={id}) in {activity.GetType().Name}. " +
                    $"Did you call SetContentView with the correct layout?");
            }
            return v;
        }

        [return: NotNull]
        public static T FindRequiredView<T>(this View root, int id, string? name = null)
            where T : View
        {
            ArgumentNullException.ThrowIfNull(root);

            var v = root.FindViewById<T>(id);
            if (v == null)
            {
                string entry = (root.Context is Activity a)
                    ? TryEntryName(a, id, name)
                    : (name ?? typeof(T).Name);

                throw new InvalidOperationException(
                    $"Missing view '{entry}' (id={id}) under {root.GetType().Name}.");
            }
            return v!;
        }

        private static string TryEntryName(Activity a, int id, string? fallback)
        {
            try
            {
                var res = a.Resources;                           
                var name = res?.GetResourceEntryName(id);  
                if (!string.IsNullOrEmpty(name))
                    return name!;
            }
            catch
            {

            }
            return fallback ?? $"0x{id:X}";
        }
    }
}

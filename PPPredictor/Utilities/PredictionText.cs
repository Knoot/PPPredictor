namespace PPPredictor.Utilities
{
    internal static class PredictionText
    {
        internal const string Unavailable = "—";
        internal const string CachedMarker = "~";

        internal static string Format(double? value, string format, string suffix = "", bool cached = false)
        {
            if (!value.HasValue) return Unavailable;
            return (cached ? CachedMarker : string.Empty) + value.Value.ToString(format) + suffix;
        }
    }
}

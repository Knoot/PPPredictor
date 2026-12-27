namespace PPPredictor.Utilities
{
    internal static class PredictionText
    {
        internal const string Unavailable = "—";

        internal static string Format(double? value, string format, string suffix = "", bool cached = false)
        {
            if (!value.HasValue) return Unavailable;
            return (cached ? "~" : string.Empty) + value.Value.ToString(format) + suffix;
        }
    }
}

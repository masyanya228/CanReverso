namespace CanAnalizer.Analize
{
    public class ActionWindow
    {
        public const double MarginMs = 3000;

        public required TimeSpan ActionStart { get; init; }
        public required TimeSpan ActionEnd { get; init; }

        public TimeSpan EffectiveEnd => ActionEnd + TimeSpan.FromMilliseconds(MarginMs);
    }
}

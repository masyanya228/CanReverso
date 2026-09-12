namespace CanAnalizer.Analize
{
    public class Candidate
    {
        public required string IdKey { get; init; }

        // 1 в позиции бита = бит реально изменился и прошёл фильтр шума
        public required byte[] ChangedBitMask { get; init; }

        public required byte[] BaselineValue { get; init; }
        public required byte[] ActionValue { get; init; }

        public int MatchedRepetitions { get; set; }
        public int TotalRepetitions { get; set; }

        public double Score => TotalRepetitions == 0 ? 0 : (double)MatchedRepetitions / TotalRepetitions;

        public SignalKind Kind { get; set; } = SignalKind.Unknown;
    }
}

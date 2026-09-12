namespace CanAnalizer.Entities
{
    public class RawFrame
    {
        public required TimeSpan Stamp { get; init; }
        public required string IdKey { get; init; }
        public required byte[] Data { get; init; }
    }
}

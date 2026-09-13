namespace CanAnalizer
{
    public class DataPointer
    {
        public string IdKey { get; init; }
        public int BitFrom { get; init; }
        public int BitTo { get; init; }
        public int BitLength => BitTo - BitFrom + 1;
    }
}
using System.Text.Json.Serialization;

namespace CanAnalizer
{
    public class DataPointer
    {
        public string IdKey { get; set; }
        public int BitFrom { get; set; }
        public int BitTo { get; set; }

        [JsonIgnore]
        public int BitLength => BitTo - BitFrom + 1;
    }
}
namespace CanAnalizer.Entities
{
    public class CanPayload
    {
        public CanId Id { get; set; } = null!;

        public byte[] Data { get; set; } = [];

        public ulong Amount { get; set; }

        public TimeSpan Updated { get; set; }
    }
}
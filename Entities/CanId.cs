namespace CanAnalizer.Entities
{
    public class CanId
    {
        public string IdHex { get; init; } = "";

        public bool Extended { get; init; }

        public string Type => Extended ? "Ext" : "Std";

        public int AmountPerSec { get; set; }

        // Момент прихода ПОСЛЕДНЕГО сообщения этого ID (любого payload'а).
        // Используется только для расчёта AmountPerSec (EMA).
        public TimeSpan LastStamp { get; set; }

        public CanPayload? LastPayload { get; set; }

        public List<CanPayload> UniqPayloads { get; set; } = [];

        public event EventHandler? PayloadUpdated;

        public void RaisePayloadUpdated() => PayloadUpdated?.Invoke(this, EventArgs.Empty);
    }
}
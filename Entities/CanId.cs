using static System.Windows.Forms.VisualStyles.VisualStyleElement.TextBox;

namespace CanAnalizer.Entities
{
    public class CanId
    {
        public string IdHex { get; init; } = "";

        public string IdKey => IdHex + (Extended ? "E" : "S");

        public bool Extended { get; init; }

        public string Type => Extended ? "Ext" : "Std";

        public int AmountPerSec { get; set; }

        // Момент прихода ПОСЛЕДНЕГО сообщения этого ID (любого payload'а).
        // Используется только для расчёта AmountPerSec (EMA).
        public TimeSpan LastStamp { get; set; }

        public CanPayload? LastPayload { get; set; }

        public List<CanPayload> UniqPayloads { get; set; } = [];

        public event EventHandler? PayloadUpdated;

        public void RaisePayloadUpdated(byte[] data)
        {
            var matchedById = Form1.ParameterDefinitions.Where(x => x.IsIDMatch(IdKey)).ToArray();
            foreach (var parameter in matchedById)
            {
                if (parameter.IsStateChanged(data))
                {
                    //todo - logging
                    //BeginInvoke() => { _resultsBox.AppendText($"{parameter.GetName()}: {parameter.GetState()}\r\n"); });
                }
            }
            PayloadUpdated?.Invoke(this, EventArgs.Empty);
        }
    }
}
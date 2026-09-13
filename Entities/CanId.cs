using CanAnalizer.Logging;

namespace CanAnalizer.Entities
{
    public class CanId
    {
        public string IdHex { get; init; } = "";

        public string IdKey => IdHex + (Extended ? "E" : "S");

        public bool Extended { get; init; }

        public string Type => Extended ? "Ext" : "Std";

        public int AmountPerSec { get; set; }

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
                    if (parameter.IsInvestigation)
                        Form1.LogViewer.AddInvestigation(parameter, LastStamp);
                    else if(parameter.IsUndefinedEnumState())
                        Form1.LogViewer.AddUndefinedEnumState(parameter, LastStamp);
                    else
                        Form1.LogViewer.AddDefined(parameter, LastStamp);
                }
            }
            PayloadUpdated?.Invoke(this, EventArgs.Empty);
        }
    }
}
namespace CanAnalizer.Logging
{
    public class Log : DataPointer
    {
        public Log(DataPointer parameter, TimeSpan time)
        {
            BitFrom = parameter.BitFrom;
            BitTo = parameter.BitTo;
            IdKey = parameter.IdKey;
            Time = time;
        }
        public TimeSpan Time { get; set; }
        public bool IsInvestigation { get; set; }
        public bool IsUndefined { get; set; }
        public bool IsNewEnumState { get; set; }
        public Guid ParameterId { get; set; }
        public string State { get; set; }
    }
}

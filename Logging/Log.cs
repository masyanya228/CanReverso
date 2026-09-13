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
        public string Name { get; set; }
        public string State { get; set; }

        public override string ToString()
        {
            if (IsInvestigation)
            {
                return $"Наблюдение: {IdKey}|{BitFrom}|{Name}|{State}";
            }
            else if (IsNewEnumState)
            {
                return $"Новое состояние enum: {IdKey}|{BitFrom}|{Name}|{State}";
            }
            else if (IsUndefined)
            {
                return $"Неизвестный {IdKey}|{BitFrom}|{State}";
            }
            else
            {
                return $"{Name}|{State}";
            }
        }
    }
}

namespace CanAnalizer.Logging
{
    public class LogService
    {
        public static List<Log> Logs = new List<Log>();

        public static void Defined(ParameterDefinition parameter, TimeSpan timeSpan)
        {
            Logs.Add(new Log(parameter, timeSpan)
            {
                IsUndefined = false,
                IsInvestigation = false,
                IsNewEnumState = false,
                State = parameter.GetState(),
                ParameterId = parameter.Id
            });
        }

        public static void Investigation(ParameterDefinition parameter, TimeSpan timeSpan)
        {
            Logs.Add(new Log(parameter, timeSpan)
            {
                IsUndefined = false,
                IsInvestigation = true,
                IsNewEnumState = false,
                State = parameter.GetState(),
                ParameterId = parameter.Id
            });
        }

        public static void UndefinedEnumState(ParameterDefinition parameter, TimeSpan timeSpan)
        {
            Logs.Add(new Log(parameter, timeSpan)
            {
                IsUndefined = false,
                IsInvestigation = false,
                IsNewEnumState = true,
                State = parameter.GetState(),
                ParameterId = parameter.Id
            });
        }

        public static void Undefined(DataPointer dataPointer, byte state, TimeSpan timeSpan)
        {
            Logs.Add(new Log(dataPointer, timeSpan)
            {
                IsUndefined = true,
                IsInvestigation = false,
                IsNewEnumState = false,
                State = state.ToString(),
            });
        }
    }
}

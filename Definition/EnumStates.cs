namespace CanAnalizer.Definition
{
    /// <summary>
    /// Сущность для описания параметра как перечисления
    /// </summary>
    public class EnumStates
    {
        public string OverrideName { get; set; }
        public Dictionary<int, string> EnumValues { get; set; }
    }
}

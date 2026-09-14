namespace CanAnalizer.Definition
{
    /// <summary>
    /// Сущность для описания параметра как перечисления
    /// </summary>
    public class EnumStates
    {
        public string OverrideName { get; set; }
        public Dictionary<int, string> EnumValues { get; set; } = [];

        public bool IsSame(int val, string name)
        {
            return EnumValues.TryGetValue(val, out string existName) && existName == name;
        }

        public bool AddOrEdit(int val, string name)
        {
            if (IsSame(val, name)) return false;
            if (EnumValues.ContainsKey(val))
            {
                EnumValues[val] = name;
                return true;
            }
            else if(EnumValues.ContainsValue(name))
            {
                var kvp = EnumValues.Single(x => x.Value == name);
                EnumValues.Remove(kvp.Key);
                EnumValues.Add(val, name);
                return true;
            }
            else
            {
                EnumValues.Add(val, name);
                return true;
            }
        }

        public int GetValByName(string name)
        {
            if (EnumValues.ContainsValue(name))
            {
                var kvp = EnumValues.Single(x => x.Value == name);
                return kvp.Key;
            }
            return 0;
        }
    }
}

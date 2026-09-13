using CanAnalizer.Definition;
using CanAnalizer.Extentions;
using System.Text.Json.Serialization;

namespace CanAnalizer;

public class ParameterDefinition : DataPointer
{
    public Guid Id { get; set; }
    public string Name { get; set; }
    public ParameterKind Kind { get; set; }
    public NumericConversionSign? ConversionSign { get; set; }
    public NumericConversionOrder? ConversionOrder { get; set; }
    public string? Unit { get; set; }
    public bool IsHide { get; set; }
    public bool IsInvestigation { get; set; }
    
    [JsonIgnore]
    public object State { get; set; }
    public EnumStates? EnumStatesInfo { get; set; }

    public string GetName() => EnumStatesInfo?.OverrideName ?? Name;

    public string GetState()
    {
        if (State is int)
        {
            if (EnumStatesInfo is not null)
            {
                if (EnumStatesInfo.EnumValues.TryGetValue((int)State, out string? enumVal))
                {
                    return enumVal ?? "-";
                }
                else
                {
                    return (int)State + "?";
                }
            }
            else
            {
                return State.ToString();
            }
        }
        else if (State is bool stateBool)
        {
            return stateBool ? "ВКЛ." : "выкл.";
        }
        else
        {
            return State?.ToString() ?? "";
        }
    }

    public bool IsUndefinedEnumState()
    {
        if (State is int && EnumStatesInfo is not null)
        {
            return !EnumStatesInfo.EnumValues.ContainsKey((int)State);
        }
        return false;
    }

    public override string ToString()
    {
        string bits = BitFrom == BitTo ? BitFrom.ToString() : $"{BitFrom}-{BitTo}";
        return Kind == ParameterKind.Flag
            ? $"[Флаг] {Name} | ID={IdKey} | бит {bits}"
            : $"[Число] {Name} | ID={IdKey} | биты {bits} | {ConversionOrder} | {ConversionSign} | {Unit}";
    }

    public bool IsIDMatch(string idKey)
    {
        if (IsHide)
        {
            return false;
        }
        return IdKey.TrimStart('0') == idKey.TrimStart('0');
    }

    public bool IsStateChanged(byte[] newBytes)
    {
        if (Kind == ParameterKind.Flag)
        {
            var prevState = State != null && State is bool && (bool)State;
            var newState = newBytes.GetBit(BitFrom);
            State = newState;
            return prevState != newState;
        }
        else if (Kind == ParameterKind.Numeric)
        {
            var prevState = State == null ? 0 : (int)State;
            var newState = newBytes.GetBits(BitFrom, BitLength, ConversionOrder!.Value, ConversionSign!.Value);
            State = newState;
            return prevState != newState;
        }
        else
        {
            throw new Exception("Нет такого типа данных");
        }
    }
}
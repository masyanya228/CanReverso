using CanAnalizer.Extentions;

namespace CanAnalizer;

public class ParameterDefinition
{
    public Guid Id { get; set; }
    public required string Name { get; init; }
    public required string IdKey { get; init; }
    public required ParameterKind Kind { get; init; }
    public required int BitFrom { get; init; }
    public required int BitTo { get; init; }
    public NumericConversionSign? ConversionSign { get; set; }
    public NumericConversionOrder? ConversionOrder { get; set; }
    public string? Unit { get; init; }
    public int BitLength => BitTo - BitFrom + 1;
    public bool IsHide { get; set; }
    public bool IsInvestigation { get; set; }
    public object State { get; set; }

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

    public bool IsStateChanged(byte[] prevBytes, byte[] newBytes, out string curState)
    {
        if (Kind == ParameterKind.Flag)
        {
            var prevState = prevBytes is not null ? prevBytes.GetBit(BitFrom) : false;
            var newState = newBytes.GetBit(BitFrom);
            State = newState;
            curState = newState.ToString();
            return prevState != newState;
        }
        else if (Kind == ParameterKind.Numeric)
        {
            var prevState = prevBytes is not null ? prevBytes.GetBits(BitFrom, BitLength, ConversionOrder!.Value, ConversionSign!.Value) : 0;
            var newState = newBytes.GetBits(BitFrom, BitLength, ConversionOrder!.Value, ConversionSign!.Value);
            State = newState;
            curState = newState.ToString();
            return prevState != newState;
        }
        else
        {
            throw new Exception("Нет такого типа данных");
        }
    }
}
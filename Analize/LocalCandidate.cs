namespace CanAnalizer.Analize;

// Кандидат, найденный в рамках ОДНОГО конкретного повтора - ещё не проверенный
// на консистентность через остальные повторы (это следующий шаг).
internal class LocalCandidate
{
    public required string IdKey { get; init; }
    public required byte[] ChangedBitMask { get; init; }
    public required byte[] BaselineValue { get; init; }
    public required byte[] ActionValue { get; init; }
    public required int RepetitionIndex { get; init; }
}

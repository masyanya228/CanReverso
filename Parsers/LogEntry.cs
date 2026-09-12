namespace CanAnalizer.Parsers;

// Одна распарсенная строка лога.
// RawLine сохраняем как есть - чтобы при записи отфильтрованного файла
// не пересобирать форматирование заново, а просто отдать исходную строку.
public record LogEntry(
    string RawLine,
    string TimeStamp,
    string IdHex,
    bool Extended,
    string Dir,
    int Bus,
    int Len,
    byte[] Data)
{
    public string IdKey => IdHex + (Extended ? "E" : "S");
}

namespace CanAnalizer.Parsers;

public static class CsvTraceParser
{
    private const char Separator = ',';

    // Читает файл, парсит строки (пропуская заголовок) и убирает подряд идущие
    // одинаковые payload'ы ОТДЕЛЬНО для каждого ID (не глобально по файлу).
    public static List<LogEntry> LoadAndDeduplicate(string path)
    {
        List<LogEntry> entries = Load(path);

        return Deduplicate(entries);
    }

    public static List<LogEntry> Load(string path)
    {
        var entries = new List<LogEntry>();

        foreach (var line in File.ReadLines(path))
        {
            if (string.IsNullOrWhiteSpace(line)) continue;
            if (IsHeaderLine(line)) continue;

            var entry = ParseLine(line);
            if (entry != null) entries.Add(entry);
        }

        return entries;
    }

    private static bool IsHeaderLine(string line) =>
        line.StartsWith("Time Stamp", StringComparison.OrdinalIgnoreCase);

    // Вынесено отдельно от чтения файла, чтобы логику дедупликации можно было
    // применить и к данным, полученным не из файла (например, из RawFrame сессии).
    public static List<LogEntry> Deduplicate(IEnumerable<LogEntry> entries)
    {
        var result = new List<LogEntry>();
        var lastPayloadByIdKey = new Dictionary<string, byte[]>();

        foreach (var entry in entries)
        {
            bool isDuplicate =
                lastPayloadByIdKey.TryGetValue(entry.IdKey, out var lastData) &&
                lastData.AsSpan().SequenceEqual(entry.Data);

            if (isDuplicate) continue;

            lastPayloadByIdKey[entry.IdKey] = entry.Data;
            result.Add(entry);
        }

        return result;
    }

    // Записывает отфильтрованные строки обратно в TSV-файл, сохраняя исходное
    // форматирование строк (пишем RawLine как есть, без пересборки).
    public static void WriteToFile(string path, IEnumerable<LogEntry> entries)
    {
        File.WriteAllLines(path, entries.Select(e => e.RawLine));
    }

    private static LogEntry? ParseLine(string line)
    {
        var fields = line.Split(Separator);

        // Минимум: TimeStamp, ID, Extended, Dir, Bus, LEN = 6 колонок,
        // дальше идут D1..D8. Лишняя запятая в конце строки даёт пустое
        // 15-е поле - оно нам не нужно и просто не читается дальше.
        if (fields.Length < 6) return null;

        string timeStamp = fields[0];
        string idHex = fields[1];

        if (!bool.TryParse(fields[2], out bool extended)) return null;

        string dir = fields[3];

        if (!int.TryParse(fields[4], out int bus)) return null;
        if (!int.TryParse(fields[5], out int len)) return null;
        if (len is < 0 or > 8) return null;

        var data = new byte[len];
        for (int i = 0; i < len; i++)
        {
            int fieldIndex = 6 + i;
            if (fieldIndex >= fields.Length) return null; // заявленный LEN больше, чем реально есть колонок

            string byteStr = fields[fieldIndex];
            if (!byte.TryParse(byteStr, System.Globalization.NumberStyles.HexNumber, null, out data[i]))
                return null;
        }

        return new LogEntry(line, timeStamp, idHex, extended, dir, bus, len, data);
    }
}
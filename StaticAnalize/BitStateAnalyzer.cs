using CanAnalizer.Entities;

namespace CanAnalizer.Analysis;

public readonly record struct BitReference(string IdHex, int BitNumber);

public static class BitStateAnalyzer
{
    // Один проход по UniqPayloads (O(N), N = число уникальных payload'ов этого ID),
    // затем константная работа по 64 битам - без вложенного цикла "бит x payload".
    public static (List<BitReference> Changed, List<BitReference> OnlyTrue, List<BitReference> OnlyFalse)
        AnalyzeSingle(CanId canId)
    {
        var everTrue = new byte[8];  // бит установлен, если хоть в одном payload'е он был 1
        var everFalse = new byte[8]; // бит установлен, если хоть в одном payload'е он был 0

        foreach (var payload in canId.UniqPayloads)
        {
            for (int i = 0; i < 8; i++)
            {
                everTrue[i] |= payload.Data[i];
                everFalse[i] |= (byte)~payload.Data[i];
            }
        }

        var changed = new List<BitReference>();
        var onlyTrue = new List<BitReference>();
        var onlyFalse = new List<BitReference>();

        for (int global = 0; global < 64; global++)
        {
            int byteIndex = global / 8;
            int bitInByte = 7 - (global % 8); // MSB первый - та же конвенция, что в BitGridControl
            int mask = 1 << bitInByte;

            bool wasTrue = (everTrue[byteIndex] & mask) != 0;
            bool wasFalse = (everFalse[byteIndex] & mask) != 0;

            if (!wasTrue && !wasFalse) continue; // UniqPayloads пуст - бит вообще не наблюдался

            var bitRef = new BitReference(canId.IdHex, global);

            if (wasTrue && wasFalse) changed.Add(bitRef);
            else if (wasTrue) onlyTrue.Add(bitRef);
            else onlyFalse.Add(bitRef);
        }

        return (changed, onlyTrue, onlyFalse);
    }

    // Проходит по всем CanId в DataBag, вызывая AnalyzeSingle для каждого,
    // и объединяет результаты в три общих массива.
    public static (List<BitReference> Changed, List<BitReference> OnlyTrue, List<BitReference> OnlyFalse)
        AnalyzeAll(DataBag dataBag)
    {
        var changed = new List<BitReference>();
        var onlyTrue = new List<BitReference>();
        var onlyFalse = new List<BitReference>();

        foreach (var canId in dataBag.IdsByKey.Values)
        {
            var (c, t, f) = AnalyzeSingle(canId);
            changed.AddRange(c);
            onlyTrue.AddRange(t);
            onlyFalse.AddRange(f);
        }

        return (changed, onlyTrue, onlyFalse);
    }
}
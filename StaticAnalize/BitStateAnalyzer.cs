using CanAnalizer.Entities;

namespace CanAnalizer.Analysis;

public readonly record struct BitReference(string IdHex, int BitNumber);

public static class BitStateAnalyzer
{
    // Один проход по UniqPayloads (O(N), N = число уникальных payload'ов этого ID),
    // затем константная работа по 64 битам - без вложенного цикла "бит x payload".
    public static BitStates AnalyzeSingle(CanId canId)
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

        return new BitStates(changed, onlyTrue, onlyFalse);
    }

    // Проходит по всем CanId в DataBag, вызывая AnalyzeSingle для каждого,
    // и объединяет результаты в три общих массива.
    public static BitStates AnalyzeAll(DataBag dataBag)
    {
        var changed = new List<BitReference>();
        var onlyTrue = new List<BitReference>();
        var onlyFalse = new List<BitReference>();

        foreach (var canId in dataBag.IdsByKey.Values)
        {
            var states = AnalyzeSingle(canId);
            changed.AddRange(states.Changed);
            onlyTrue.AddRange(states.OnlyTrue);
            onlyFalse.AddRange(states.OnlyFalse);
        }

        return new BitStates(changed, onlyTrue, onlyFalse);
    }

    public static BitStates Merge(BitStates oldState, CanId canId)
    {
        var newStates= AnalyzeSingle(canId);
        // Множества старых данных ТОЛЬКО по этому IdHex (для О(1) поиска)
        var oldChangedSet = oldState.Changed
            .Where(b => b.IdHex == canId.IdHex)
            .Select(b => b.BitNumber)
            .ToHashSet();
        var oldTrueSet = oldState.OnlyTrue
            .Where(b => b.IdHex == canId.IdHex)
            .Select(b => b.BitNumber)
            .ToHashSet();
        var oldFalseSet = oldState.OnlyFalse
            .Where(b => b.IdHex == canId.IdHex)
            .Select(b => b.BitNumber)
            .ToHashSet();

        var newChangedSet = newStates.Changed.Select(b => b.BitNumber).ToHashSet();
        var newTrueSet = newStates.OnlyTrue.Select(b => b.BitNumber).ToHashSet();
        var newFalseSet = newStates.OnlyFalse.Select(b => b.BitNumber).ToHashSet();

        var mergedChanged = new List<BitReference>();
        var mergedTrue = new List<BitReference>();
        var mergedFalse = new List<BitReference>();

        for (int bit = 0; bit < 64; bit++)
        {
            bool wasChanged = oldChangedSet.Contains(bit);
            bool wasTrue = oldTrueSet.Contains(bit);
            bool wasFalse = oldFalseSet.Contains(bit);

            bool isChanged = newChangedSet.Contains(bit);
            bool isTrue = newTrueSet.Contains(bit);
            bool isFalse = newFalseSet.Contains(bit);

            // Бит не наблюдался ни в старом, ни в новом состоянии
            if (!wasChanged && !wasTrue && !wasFalse && !isChanged && !isTrue && !isFalse)
                continue;

            var bitRef = new BitReference(canId.IdHex, bit);

            bool everChanged =
                wasChanged || isChanged ||           // уже был Changed раньше или сейчас
                (wasTrue && isFalse) ||               // был только True, а теперь встретился False
                (wasFalse && isTrue);                 // был только False, а теперь встретился True

            if (everChanged)
            {
                mergedChanged.Add(bitRef);
            }
            else if (wasTrue || isTrue)
            {
                mergedTrue.Add(bitRef);
            }
            else // wasFalse || isFalse
            {
                mergedFalse.Add(bitRef);
            }
        }

        // Остальные ID (не canId.IdHex) переносим из старого состояния без изменений
        var untouchedChanged = oldState.Changed.Where(b => b.IdHex != canId.IdHex);
        var untouchedTrue = oldState.OnlyTrue.Where(b => b.IdHex != canId.IdHex);
        var untouchedFalse = oldState.OnlyFalse.Where(b => b.IdHex != canId.IdHex);

        return new BitStates
        {
            Changed = untouchedChanged.Concat(mergedChanged).ToList(),
            OnlyTrue = untouchedTrue.Concat(mergedTrue).ToList(),
            OnlyFalse = untouchedFalse.Concat(mergedFalse).ToList(),
        };
    }

    public static BitStates Merge(BitStates oldState, BitStates newStates)
    {
        // Группируем все записи по IdHex -> HashSet<BitNumber> для O(1) поиска
        var oldChanged = GroupByIdHex(oldState.Changed);
        var oldTrue = GroupByIdHex(oldState.OnlyTrue);
        var oldFalse = GroupByIdHex(oldState.OnlyFalse);

        var newChanged = GroupByIdHex(newStates.Changed);
        var newTrue = GroupByIdHex(newStates.OnlyTrue);
        var newFalse = GroupByIdHex(newStates.OnlyFalse);

        // Все ID, которые встречаются хоть где-то (старое или новое состояние)
        var allIds = new HashSet<string>(oldChanged.Keys);
        allIds.UnionWith(oldTrue.Keys);
        allIds.UnionWith(oldFalse.Keys);
        allIds.UnionWith(newChanged.Keys);
        allIds.UnionWith(newTrue.Keys);
        allIds.UnionWith(newFalse.Keys);

        var mergedChanged = new List<BitReference>();
        var mergedTrue = new List<BitReference>();
        var mergedFalse = new List<BitReference>();

        foreach (var idHex in allIds)
        {
            var oChanged = oldChanged.GetValueOrDefault(idHex);
            var oTrue = oldTrue.GetValueOrDefault(idHex);
            var oFalse = oldFalse.GetValueOrDefault(idHex);

            var nChanged = newChanged.GetValueOrDefault(idHex);
            var nTrue = newTrue.GetValueOrDefault(idHex);
            var nFalse = newFalse.GetValueOrDefault(idHex);

            for (int bit = 0; bit < 64; bit++)
            {
                bool wasChanged = oChanged?.Contains(bit) == true;
                bool wasTrue = oTrue?.Contains(bit) == true;
                bool wasFalse = oFalse?.Contains(bit) == true;

                bool isChanged = nChanged?.Contains(bit) == true;
                bool isTrue = nTrue?.Contains(bit) == true;
                bool isFalse = nFalse?.Contains(bit) == true;

                if (!wasChanged && !wasTrue && !wasFalse && !isChanged && !isTrue && !isFalse)
                    continue;

                var bitRef = new BitReference(idHex, bit);

                bool everChanged =
                    wasChanged || isChanged ||
                    (wasTrue && isFalse) ||
                    (wasFalse && isTrue);

                if (everChanged)
                    mergedChanged.Add(bitRef);
                else if (wasTrue || isTrue)
                    mergedTrue.Add(bitRef);
                else
                    mergedFalse.Add(bitRef);
            }
        }

        return new BitStates
        {
            Changed = mergedChanged,
            OnlyTrue = mergedTrue,
            OnlyFalse = mergedFalse,
        };
    }

    private static Dictionary<string, HashSet<int>> GroupByIdHex(List<BitReference> refs)
    {
        var dict = new Dictionary<string, HashSet<int>>();
        foreach (var r in refs)
        {
            if (!dict.TryGetValue(r.IdHex, out var set))
            {
                set = new HashSet<int>();
                dict[r.IdHex] = set;
            }
            set.Add(r.BitNumber);
        }
        return dict;
    }
}
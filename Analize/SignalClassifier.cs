namespace CanAnalizer.Analize;

public static class SignalClassifier
{
    // Больше 2 разных фактических значений для одного и того же bit-паттерна
    // через повторы - явный признак числового поля, а не бинарного флага.
    private const int NumericDistinctValuesThreshold = 2;

    // Если найденное значение держится не дольше 3 кадров этого ID подряд,
    // прежде чем измениться обратно - это похоже на импульс подтверждения (триггер).
    private const int TriggerMaxHoldFrames = 3;

    public static void Classify(Candidate candidate, AnalysisSession session)
    {
        var distinctValues = new HashSet<string>();
        var holdDurationsFrames = new List<int>();

        foreach (var rep in session.Repetitions)
        {
            var framesOfId = session.CollectedFrames
                .Where(f => f.IdKey == candidate.IdKey && f.Stamp >= rep.ActionStart && f.Stamp <= rep.EffectiveEnd)
                .OrderBy(f => f.Stamp)
                .ToList();

            int firstChangeIndex = -1;
            for (int i = 0; i < framesOfId.Count; i++)
            {
                if (!MatchesMaskedDiff(candidate.BaselineValue, framesOfId[i].Data, candidate.ChangedBitMask))
                    continue;
                firstChangeIndex = i;
                distinctValues.Add(Convert.ToHexString(framesOfId[i].Data));
                break;
            }

            if (firstChangeIndex < 0) continue;

            // Считаем, сколько кадров подряд держится именно то значение, которое появилось первым
            var heldValue = framesOfId[firstChangeIndex].Data;
            int held = 1;
            for (int i = firstChangeIndex + 1; i < framesOfId.Count; i++)
            {
                if (heldValue.AsSpan().SequenceEqual(framesOfId[i].Data)) held++;
                else break;
            }
            holdDurationsFrames.Add(held);
        }

        double avgHold = holdDurationsFrames.Count > 0 ? holdDurationsFrames.Average() : 0;

        candidate.Kind = distinctValues.Count > NumericDistinctValuesThreshold
            ? SignalKind.Numeric
            : avgHold <= TriggerMaxHoldFrames
                ? SignalKind.Trigger
                : SignalKind.Flag;
    }

    // Совпадением считаем, если XOR(baseline, value) даёт хотя бы один установленный
    // бит именно на позициях, отмеченных в маске изменённых бит этого кандидата.
    private static bool MatchesMaskedDiff(byte[] baseline, byte[] value, byte[] mask)
    {
        if (baseline.Length != value.Length || value.Length != mask.Length) return false;

        for (int i = 0; i < mask.Length; i++)
        {
            if (mask[i] == 0) continue;
            if (((baseline[i] ^ value[i]) & mask[i]) != 0) return true;
        }
        return false;
    }
}
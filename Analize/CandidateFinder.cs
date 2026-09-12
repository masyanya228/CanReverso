namespace CanAnalizer.Analize;

public static class CandidateFinder
{
    internal static List<LocalCandidate> FindLocalCandidates(
        AnalysisSession session, Dictionary<string, byte[]> noiseMasks)
    {
        var result = new List<LocalCandidate>();

        for (int repIndex = 0; repIndex < session.Repetitions.Count; repIndex++)
        {
            var rep = session.Repetitions[repIndex];

            // "До" - последнее значение каждого ID СТРОГО до нажатия кнопки действия.
            var baselineByIdKey = session.CollectedFrames
                .Where(f => f.Stamp < rep.ActionStart)
                .GroupBy(f => f.IdKey)
                .ToDictionary(g => g.Key, g => g.OrderBy(f => f.Stamp).Last().Data);

            var windowFrames = session.CollectedFrames
                .Where(f => f.Stamp >= rep.ActionStart && f.Stamp <= rep.EffectiveEnd)
                .OrderBy(f => f.Stamp);

            // Не плодим дубликаты одного и того же паттерна внутри одного повтора
            var seenPatterns = new HashSet<string>();

            foreach (var frame in windowFrames)
            {
                if (!baselineByIdKey.TryGetValue(frame.IdKey, out var baseline)) continue;
                if (baseline.Length != frame.Data.Length) continue;

                var noise = noiseMasks.TryGetValue(frame.IdKey, out var m)
                    ? m
                    : new byte[baseline.Length];

                var diff = new byte[baseline.Length];
                bool anyBitChanged = false;

                for (int i = 0; i < baseline.Length; i++)
                {
                    diff[i] = (byte)((baseline[i] ^ frame.Data[i]) & ~noise[i]);
                    if (diff[i] != 0) anyBitChanged = true;
                }

                if (!anyBitChanged) continue;

                string patternKey = frame.IdKey + ":" + Convert.ToHexString(diff);
                if (!seenPatterns.Add(patternKey)) continue;

                result.Add(new LocalCandidate
                {
                    IdKey = frame.IdKey,
                    ChangedBitMask = diff,
                    BaselineValue = baseline,
                    ActionValue = frame.Data,
                    RepetitionIndex = repIndex
                });
            }
        }

        return result;
    }
}
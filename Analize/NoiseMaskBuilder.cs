namespace CanAnalizer.Analize;

// Строит для каждого IdKey маску "живых" бит - тех, что меняются сами по себе
// (счётчики, чек-суммы, посторонние сигналы) даже без физического действия.
// Дальнейший поиск кандидатов игнорирует эти биты через AND NOT mask.
public static class NoiseMaskBuilder
{
    public static Dictionary<string, byte[]> Build(AnalysisSession session)
    {
        var segments = BuildBaselineSegments(session);

        var payloadsByIdKey = new Dictionary<string, List<byte[]>>();
        foreach (var frame in session.CollectedFrames)
        {
            if (!IsInsideAnySegment(frame.Stamp, segments)) continue;

            if (!payloadsByIdKey.TryGetValue(frame.IdKey, out var list))
            {
                list = [];
                payloadsByIdKey[frame.IdKey] = list;
            }
            list.Add(frame.Data);
        }

        var masks = new Dictionary<string, byte[]>();
        foreach (var (idKey, payloads) in payloadsByIdKey)
        {
            if (payloads.Count == 0) continue;

            int len = payloads[0].Length;
            var mask = new byte[len];
            var first = payloads[0];

            foreach (var p in payloads)
            {
                if (p.Length != len) continue; // защита от кадров другой длины (не должно случаться)
                for (int i = 0; i < len; i++)
                    mask[i] |= (byte)(first[i] ^ p[i]);
            }

            masks[idKey] = mask;
        }

        return masks;
    }

    // Baseline = всё время сессии ВНЕ [ActionStart_i .. ActionEnd_i + Margin] для каждого повтора.
    private static List<(TimeSpan start, TimeSpan end)> BuildBaselineSegments(AnalysisSession session)
    {
        var segments = new List<(TimeSpan, TimeSpan)>();
        var cursor = session.SessionStart;

        foreach (var rep in session.Repetitions.OrderBy(r => r.ActionStart))
        {
            if (rep.ActionStart > cursor)
                segments.Add((cursor, rep.ActionStart));
            cursor = rep.EffectiveEnd;
        }

        if (session.SessionEnd > cursor)
            segments.Add((cursor, session.SessionEnd));

        return segments;
    }

    private static bool IsInsideAnySegment(TimeSpan stamp, List<(TimeSpan start, TimeSpan end)> segments)
    {
        foreach (var (start, end) in segments)
            if (stamp >= start && stamp <= end) return true;
        return false;
    }
}
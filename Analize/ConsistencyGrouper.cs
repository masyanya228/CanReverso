namespace CanAnalizer.Analize;

internal static class ConsistencyGrouper
{
    internal static List<Candidate> Group(
        List<LocalCandidate> localCandidates, int totalRepetitions, double scoreThreshold)
    {
        if (totalRepetitions == 0) return [];

        // Группируем по (IdKey, набор изменившихся бит) - именно ПОЗИЦИЯ бит важна,
        // а не конкретное значение, т.к. значение может отличаться между повторами
        // (например, для числовых полей).
        var groups = localCandidates.GroupBy(c => c.IdKey + ":" + Convert.ToHexString(c.ChangedBitMask));

        var result = new List<Candidate>();

        foreach (var group in groups)
        {
            int matchedRepetitions = group.Select(c => c.RepetitionIndex).Distinct().Count();
            double score = (double)matchedRepetitions / totalRepetitions;

            if (score < scoreThreshold) continue;

            // Пример "до/после" берём из последнего подтвердившего повтора - просто для отображения
            var example = group.OrderBy(c => c.RepetitionIndex).Last();

            result.Add(new Candidate
            {
                IdKey = example.IdKey,
                ChangedBitMask = example.ChangedBitMask,
                BaselineValue = example.BaselineValue,
                ActionValue = example.ActionValue,
                MatchedRepetitions = matchedRepetitions,
                TotalRepetitions = totalRepetitions
            });
        }

        return result.OrderByDescending(c => c.Score).ToList();
    }
}

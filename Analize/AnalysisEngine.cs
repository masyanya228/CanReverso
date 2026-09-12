namespace CanAnalizer.Analize;

public static class AnalysisEngine
{
    public const double DefaultScoreThreshold = 0.8;

    public static List<Candidate> Analyze(AnalysisSession session, double scoreThreshold = DefaultScoreThreshold)
    {
        session.CollectedFrames = session.Frames.ToArray().AsReadOnly();
        var noiseMasks = NoiseMaskBuilder.Build(session);
        var localCandidates = CandidateFinder.FindLocalCandidates(session, noiseMasks);
        var candidates = ConsistencyGrouper.Group(localCandidates, session.Repetitions.Count, scoreThreshold);

        foreach (var candidate in candidates)
            SignalClassifier.Classify(candidate, session);

        return candidates;
    }
}
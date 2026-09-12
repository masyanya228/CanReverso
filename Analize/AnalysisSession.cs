using CanAnalizer.Entities;

using System.IO.Ports;
using System.Text;

namespace CanAnalizer.Analize
{
    public class AnalysisSession
    {
        public List<RawFrame> Frames { get; } = [];
        public IReadOnlyList<RawFrame> CollectedFrames { get; set; } = [];
        public List<ActionWindow> Repetitions { get; } = [];

        public TimeSpan SessionStart { get; set; }
        public TimeSpan SessionEnd { get; set; }
    }
}

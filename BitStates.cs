using CanAnalizer.Analysis;

namespace CanAnalizer
{
    internal class BitStates
    {
        public BitStates()
        {
        }

        public List<BitReference> Changed { get; set; }
        public List<BitReference> OnlyTrue { get; set; }
        public List<BitReference> OnlyFalse { get; set; }
    }
}
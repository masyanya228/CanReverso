using CanAnalizer.Analysis;

namespace CanAnalizer
{
    public class BitStates
    {
        public BitStates()
        {
        }

        public BitStates(List<BitReference> changed, List<BitReference> onlyTrue, List<BitReference> onlyFalse)
        {
            Changed = changed;
            OnlyTrue = onlyTrue;
            OnlyFalse = onlyFalse;
        }

        public List<BitReference> Changed { get; set; }
        public List<BitReference> OnlyTrue { get; set; }
        public List<BitReference> OnlyFalse { get; set; }
    }
}
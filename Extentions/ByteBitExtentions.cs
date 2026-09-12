namespace CanAnalizer.Extentions
{
    public static class ByteBitExtentions
    {
        public static bool IsHexDigit(this char c) =>
            c is >= '0' and <= '9' or >= 'A' and <= 'F' or >= 'a' and <= 'f';

        public static byte[] HexToBytes(this string hex)
        {
            var bytes = new byte[hex.Length / 2];
            for (int i = 0; i < bytes.Length; i++)
                bytes[i] = Convert.ToByte(hex.Substring(i * 2, 2), 16);
            return bytes;
        }

        public static Dictionary<int, int> CountNoticedBits(this IEnumerable<byte[]> byteArrays)
        {
            var bitCounts = new Dictionary<int, int>();

            foreach (var bytes in byteArrays)
            {
                if (bytes == null || bytes.Length != 8)
                    continue;

                for (int byteIndex = 0; byteIndex < 8; byteIndex++)
                {
                    byte b = bytes[byteIndex];

                    for (int bitIndexInByte = 0; bitIndexInByte < 8; bitIndexInByte++)
                    {
                        int globalBitIndex = byteIndex * 8 + bitIndexInByte;
                        if ((b & (1 << (7 - bitIndexInByte))) != 0)
                        {
                            if (!bitCounts.ContainsKey(globalBitIndex))
                                bitCounts[globalBitIndex] = 0;
                            bitCounts[globalBitIndex]++;
                        }
                    }
                }
            }
            return bitCounts;
        }

        public static bool GetBit(this byte[] data, int bitNum)
        {
            int byteIndex = bitNum / 8;
            int bitPosition = 7 - (bitNum % 8);
            byte b = data[byteIndex];
            return ((b >> bitPosition) & 1) == 1;
        }
        public static int GetBits(this byte[] data, int bitOffset, int count, NumericConversionOrder order, NumericConversionSign sign)
        {
            int result = 0;

            for (int i = 0; i < count; i++)
            {
                int bitNum = bitOffset + i;
                int byteIndex = bitNum / 8;
                int bitPos = 7 - (bitNum % 8);
                int bit = (data[byteIndex] >> bitPos) & 1;

                if (order == NumericConversionOrder.Direct)
                {
                    result = (result << 1) | bit;
                }
                else
                {
                    result |= bit << i;
                }
            }

            if (sign == NumericConversionSign.Signed)
            {
                if (count < 32 && (result & (1 << (count - 1))) != 0)
                {
                    result |= ~0 << count;
                }
            }
            return result;
        }
    }
}

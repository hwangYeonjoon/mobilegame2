using System;

namespace ScrapGuard.Core
{
    public static class CouponRules
    {
        public const int MaxCodeLength = 24;
        public static bool TryNormalize(string input, out string code)
        {
            code = "";
            if (input == null || input.Length > 64) return false;
            string normalized = input.Trim().ToUpperInvariant();
            if (normalized.Length < 4 || normalized.Length > MaxCodeLength) return false;
            foreach (char c in normalized)
                if (!(c >= 'A' && c <= 'Z') && !(c >= '0' && c <= '9')) return false;
            code = normalized;
            return true;
        }
    }
}

namespace Windows_Programming_project
{
    public static class PromoCodes
    {
        private static readonly Dictionary<string, decimal> Codes = new()
        {
            { "WASIA10", 10 },
            { "VIP",     15 },
            { "WASIA20", 20 }
        };

        public static bool TryGetDiscount(string code, out decimal percent)
            => Codes.TryGetValue(code.Trim().ToUpperInvariant(), out percent);

        public static string AvailableCodesText => string.Join(", ", Codes.Keys);
    }
}
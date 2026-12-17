namespace Windows_Programming_project
{
    internal sealed class LoginSessionRecord
    {
        public string Username { get; init; } = "";
        public string Role { get; init; } = "";
        public DateTime LoginAt { get; init; }
        public DateTime? LogoutAt { get; init; }
        public int InvoiceCount { get; init; }
        public decimal TotalSales { get; init; }
    }
}
namespace Windows_Programming_project
{
    public class OrderRecord
    {
        public int OrderNumber { get; set; }
        public DateTime OrderTime { get; set; }
        public string CashierName { get; set; } = "";
        public string CustomerName { get; set; } = "";
        public string OrderType { get; set; } = "";
        public List<string> Items { get; } = new List<string>();
        public decimal Subtotal { get; set; }
        public decimal DiscountAmount { get; set; }
        public decimal FinalTotal { get; set; }
    }
}
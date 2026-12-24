namespace OPA_Pay.ViewModels
{
    public class DashboardViewModel
    {
        public int AccountCount { get; set; }
        public int TransferCount { get; set; }
        public decimal TotalBalance { get; set; }
        public int UnreadNotifications { get; set; }
        public List<MonthlyTransferStat> MonthlyTransfers { get; set; } = new();
    }

    public class MonthlyTransferStat
    {
        public string Month { get; set; } = string.Empty;
        public decimal Amount { get; set; }
    }
}

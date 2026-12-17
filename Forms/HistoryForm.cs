using System.Drawing;
using System.Windows.Forms;

namespace Windows_Programming_project
{
    public class HistoryForm : Form
    {
        public HistoryForm(List<OrderRecord> orders)
        {
            this.Text = "سجل طلبات ومبيعات اليوم — كافيه الوسية";
            this.Size = new Size(640, 560);
            this.StartPosition = FormStartPosition.CenterParent;
            this.BackColor = AppTheme.BgBlack;
            this.ForeColor = AppTheme.TextLight;
            this.RightToLeft = RightToLeft.Yes;
            this.Font = new Font("Segoe UI", 10F);

            decimal totalRevenue = 0;
            foreach (var o in orders) totalRevenue += o.FinalTotal;

            Label lblSummary = new Label
            {
                Text = $"عدد طلبات اليوم: {orders.Count}   |   إجمالي المبيعات: {totalRevenue:0.00} EGP",
                Dock = DockStyle.Top,
                Height = 50,
                BackColor = AppTheme.PanelDark,
                ForeColor = AppTheme.GoldMain,
                Font = new Font("Segoe UI", 12.5F, FontStyle.Bold),
                TextAlign = ContentAlignment.MiddleCenter
            };

            TreeView tvHistory = new TreeView
            {
                Dock = DockStyle.Fill,
                BackColor = AppTheme.BgBlack,
                ForeColor = AppTheme.TextLight,
                LineColor = AppTheme.GoldMain,
                Font = new Font("Segoe UI", 10.5F),
                BorderStyle = BorderStyle.FixedSingle
            };

            if (orders.Count == 0)
            {
                tvHistory.Nodes.Add("لا توجد طلبات مكتملة اليوم حتى الآن.");
            }
            else
            {
                foreach (var o in orders)
                {
                    TreeNode parent = new TreeNode($"🧾 طلب #{o.OrderNumber} — {o.CustomerName} ({o.OrderType}) — {o.FinalTotal:0.00} EGP  [{o.OrderTime:hh:mm tt}]")
                    {
                        ForeColor = AppTheme.GoldMain
                    };
                    parent.Nodes.Add($"👤 الكاشير: {o.CashierName}");
                    foreach (var item in o.Items)
                        parent.Nodes.Add($" {item}");
                    if (o.DiscountAmount > 0)
                        parent.Nodes.Add($" خصم مطبق: -{o.DiscountAmount:0.00} EGP");

                    tvHistory.Nodes.Add(parent);
                }
                tvHistory.ExpandAll();
            }

            this.Controls.Add(tvHistory);
            this.Controls.Add(lblSummary);
        }
    }
}
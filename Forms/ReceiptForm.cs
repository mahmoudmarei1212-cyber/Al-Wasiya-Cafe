using System.Drawing;
using System.IO;
using System.Text;
using System.Windows.Forms;

namespace Windows_Programming_project
{
    public class ReceiptForm : Form
    {
        private readonly string receiptContent;

        public ReceiptForm(OrderRecord order, string logoPath)
        {
            this.Text = $"فاتورة طلب #{order.OrderNumber} — كافيه الوسية";
            this.Size = new Size(460, 620);
            this.StartPosition = FormStartPosition.CenterParent;
            this.BackColor = AppTheme.BgBlack;
            this.ForeColor = AppTheme.TextLight;
            this.RightToLeft = RightToLeft.Yes;
            this.Font = new Font("Segoe UI", 10F);

            StringBuilder sb = new StringBuilder();
            sb.AppendLine("==========================================");
            sb.AppendLine("☕ الوسية كافيه | AL-WASIA CAFÉ");
            sb.AppendLine("\"مذاق استثنائي ... في كل كوب\"");
            sb.AppendLine("==========================================");
            sb.AppendLine($"رقم الطلب: #{order.OrderNumber}");
            sb.AppendLine($"التاريخ: {order.OrderTime:yyyy/MM/dd  hh:mm tt}");
            sb.AppendLine($"الكاشير: {order.CashierName}");
            sb.AppendLine($"العميل: {order.CustomerName}");
            sb.AppendLine($"نوع الطلب: {order.OrderType}");
            sb.AppendLine("------------------------------------------");
            foreach (var item in order.Items)
                sb.AppendLine($"• {item}");
            sb.AppendLine("------------------------------------------");
            sb.AppendLine($"المجموع: {order.Subtotal:0.00} EGP");
            if (order.DiscountAmount > 0)
                sb.AppendLine($"الخصم: -{order.DiscountAmount:0.00} EGP");
            sb.AppendLine($"الإجمالي النهائي: {order.FinalTotal:0.00} EGP");
            sb.AppendLine("==========================================");
            sb.AppendLine("شكراً لزيارتكم كافيه الوسية!");
            receiptContent = sb.ToString();

            PictureBox pic = new PictureBox
            {
                Dock = DockStyle.Top,
                Height = 90,
                SizeMode = PictureBoxSizeMode.Zoom,
                Image = ImageHelper.LoadImageKeepAspect(logoPath, "الوسية", 95, 85)
            };

            TextBox txtReceipt = new TextBox
            {
                Dock = DockStyle.Fill,
                Multiline = true,
                ReadOnly = true,
                ScrollBars = ScrollBars.Vertical,
                BackColor = AppTheme.PanelDark,
                ForeColor = AppTheme.GoldMain,
                BorderStyle = BorderStyle.FixedSingle,
                Font = new Font("Segoe UI", 10.5F, FontStyle.Bold),
                TextAlign = HorizontalAlignment.Center,
                Text = receiptContent
            };

            Panel pnlBtns = new Panel { Dock = DockStyle.Bottom, Height = 55, Padding = new Padding(10) };
            Button btnSave = UiFactory.CreateStyledButton("💾 حفظ الفاتورة (TXT)", AppTheme.GoldMain, AppTheme.BgBlack);
            btnSave.Dock = DockStyle.Right;
            btnSave.Width = 200;
            btnSave.Click += (s, e) =>
            {
                using (SaveFileDialog sfd = new SaveFileDialog { Filter = "Text File|*.txt", FileName = $"AlWasia_Order_{order.OrderNumber}.txt" })
                {
                    if (sfd.ShowDialog() == DialogResult.OK)
                    {
                        File.WriteAllText(sfd.FileName, receiptContent, Encoding.UTF8);
                        MessageBox.Show("تم حفظ الفاتورة بنجاح!", "تم الحفظ", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    }
                }
            };

            Button btnClose = UiFactory.CreateStyledButton("إغلاق", Color.FromArgb(65, 58, 50), AppTheme.TextLight);
            btnClose.Dock = DockStyle.Left;
            btnClose.Width = 120;
            btnClose.Click += (s, e) => this.Close();

            pnlBtns.Controls.Add(btnSave);
            pnlBtns.Controls.Add(btnClose);

            this.Controls.Add(txtReceipt);
            this.Controls.Add(pic);
            this.Controls.Add(pnlBtns);
        }
    }
}
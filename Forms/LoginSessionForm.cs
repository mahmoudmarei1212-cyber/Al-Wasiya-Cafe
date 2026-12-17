using System.Drawing;
using System.Windows.Forms;

namespace Windows_Programming_project
{
    public class LoginSessionForm : Form
    {
        internal LoginSessionForm(List<LoginSessionRecord> sessions)
        {
            Text = "سجل الدخول والخروج — للمدير فقط";
            Size = new Size(1050, 600);
            MinimumSize = new Size(850, 420);
            StartPosition = FormStartPosition.CenterParent;
            BackColor = AppTheme.BgBlack;
            ForeColor = AppTheme.TextLight;
            RightToLeft = RightToLeft.Yes;
            Font = new Font("Segoe UI", 10F);

            var grid = new DataGridView
            {
                Dock = DockStyle.Fill,
                ReadOnly = true,
                AllowUserToAddRows = false,
                AllowUserToDeleteRows = false,
                AllowUserToResizeRows = false,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
                BackgroundColor = AppTheme.BgBlack,
                BorderStyle = BorderStyle.None,
                RowHeadersVisible = false,
                RightToLeft = RightToLeft.Yes,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                EnableHeadersVisualStyles = false
            };
            grid.ColumnHeadersDefaultCellStyle.BackColor = AppTheme.PanelDark;
            grid.ColumnHeadersDefaultCellStyle.ForeColor = AppTheme.GoldMain;
            grid.ColumnHeadersDefaultCellStyle.Font = new Font("Segoe UI", 10F, FontStyle.Bold);
            grid.DefaultCellStyle.BackColor = AppTheme.BgBlack;
            grid.DefaultCellStyle.ForeColor = AppTheme.TextLight;
            grid.DefaultCellStyle.SelectionBackColor = AppTheme.CardDark;
            grid.DefaultCellStyle.SelectionForeColor = AppTheme.GoldMain;
            grid.GridColor = AppTheme.CardDark;

            grid.Columns.Add("Username", "اسم المستخدم");
            grid.Columns.Add("Role", "الصلاحية");
            grid.Columns.Add("LoginAt", "تاريخ ووقت الدخول");
            grid.Columns.Add("LogoutAt", "تاريخ ووقت الخروج");
            grid.Columns.Add("InvoiceCount", "عدد الفواتير");
            grid.Columns.Add("TotalSales", "إجمالي المبيعات (جنيه)");
            grid.Columns[0].FillWeight = 145;
            grid.Columns[1].FillWeight = 75;
            grid.Columns[2].FillWeight = 125;
            grid.Columns[3].FillWeight = 125;
            grid.Columns[4].FillWeight = 75;
            grid.Columns[5].FillWeight = 115;

            foreach (var session in sessions)
            {
                string roleName = session.Role switch
                {
                    nameof(UserRole.Admin) => "مدير",
                    nameof(UserRole.Barista) => "باريستا",
                    _ => "كاشير"
                };
                grid.Rows.Add(
                    session.Username,
                    roleName,
                    session.LoginAt.ToString("yyyy/MM/dd hh:mm:ss tt"),
                    session.LogoutAt?.ToString("yyyy/MM/dd hh:mm:ss tt") ?? "الجلسة ما زالت مفتوحة",
                    session.InvoiceCount,
                    session.TotalSales.ToString("N2"));
            }

            if (sessions.Count == 0)
            {
                var empty = new Label
                {
                    Text = "لا توجد جلسات مسجلة حتى الآن.",
                    Dock = DockStyle.Top,
                    Height = 42,
                    TextAlign = ContentAlignment.MiddleCenter,
                    ForeColor = AppTheme.TextMuted,
                    BackColor = AppTheme.PanelDark
                };
                Controls.Add(grid);
                Controls.Add(empty);
            }
            else
            {
                Controls.Add(grid);
            }
        }
    }
}
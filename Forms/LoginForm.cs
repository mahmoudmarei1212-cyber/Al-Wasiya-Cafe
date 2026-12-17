using System.Drawing;
using System.Windows.Forms;

namespace Windows_Programming_project
{
    public class LoginForm : Form
    {
        public string CashierName { get; private set; } = "";
        public UserRole AuthenticatedRole { get; private set; }
        private TextBox txtUser, txtPass;
        private readonly SqlServerOrderStore userStore;

        internal LoginForm(string logoPath, SqlServerOrderStore userStore)
        {
            this.userStore = userStore;
            this.Text = "تسجيل الدخول — كافيه الوسية";
            this.Size = new Size(430, 450);
            this.StartPosition = FormStartPosition.CenterScreen;
            this.FormBorderStyle = FormBorderStyle.FixedDialog;
            this.MaximizeBox = false;
            this.BackColor = AppTheme.BgBlack;
            this.ForeColor = AppTheme.TextLight;
            this.RightToLeft = RightToLeft.Yes;
            this.Font = new Font("Segoe UI", 10F);

            PictureBox pic = new PictureBox
            {
                Location = new Point(145, 20),
                Size = new Size(130, 120),
                SizeMode = PictureBoxSizeMode.Zoom,
                Image = ImageHelper.LoadImageKeepAspect(logoPath, "الوسية", 130, 120)
            };

            Label lblTitle = new Label
            {
                Text = "نظام كاشير كافيه الوسية",
                Font = new Font("Segoe UI", 14.5F, FontStyle.Bold),
                ForeColor = AppTheme.GoldMain,
                Location = new Point(20, 150),
                Size = new Size(375, 32),
                TextAlign = ContentAlignment.MiddleCenter
            };

            Label lblUser = new Label { Text = "اسم المستخدم:", Location = new Point(290, 205), AutoSize = true, ForeColor = AppTheme.GoldMain };
            txtUser = new TextBox
            {
                Text = "",
                PlaceholderText = "اكتب اسم المستخدم...",
                Location = new Point(45, 202),
                Width = 235,
                BackColor = AppTheme.PanelDark,
                ForeColor = AppTheme.TextLight,
                BorderStyle = BorderStyle.FixedSingle
            };

            Label lblPass = new Label { Text = "كلمة المرور:", Location = new Point(290, 252), AutoSize = true, ForeColor = AppTheme.GoldMain };
            txtPass = new TextBox
            {
                Location = new Point(45, 249),
                Width = 235,
                PasswordChar = '*',
                UseSystemPasswordChar = true,
                BackColor = AppTheme.PanelDark,
                ForeColor = AppTheme.GoldMain,
                BorderStyle = BorderStyle.FixedSingle
            };

            Button btnLogin = UiFactory.CreateStyledButton("✔ دخول للنظام", AppTheme.GoldMain, AppTheme.BgBlack);
            btnLogin.Location = new Point(45, 305);
            btnLogin.Size = new Size(330, 42);
            btnLogin.Click += (s, e) =>
            {
                string enteredName = txtUser.Text.Trim();
                string enteredPass = txtPass.Text;

                if (string.IsNullOrWhiteSpace(enteredName))
                {
                    MessageBox.Show("من فضلك اكتب اسم الكاشير أولاً.", "تنبيه", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                if (userStore.TryAuthenticate(enteredName, enteredPass, out string authenticatedName, out UserRole role))
                {
                    CashierName = authenticatedName;
                    AuthenticatedRole = role;
                    this.DialogResult = DialogResult.OK;
                    this.Close();
                }
                else
                {
                    MessageBox.Show("اسم الكاشير أو كلمة المرور غير صحيحة!", "خطأ في الدخول", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            };

            Button btnExit = UiFactory.CreateStyledButton("خروج", Color.FromArgb(60, 52, 48), AppTheme.TextLight);
            btnExit.Location = new Point(45, 356);
            btnExit.Size = new Size(330, 36);
            btnExit.Click += (s, e) => { this.DialogResult = DialogResult.Cancel; this.Close(); };

            this.AcceptButton = btnLogin;
            this.Controls.AddRange(new Control[] { pic, lblTitle, lblUser, txtUser, lblPass, txtPass, btnLogin, btnExit });
        }
    }
}
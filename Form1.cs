using System.ComponentModel;
using System.Drawing;
using System.Windows.Forms;

namespace Windows_Programming_project
{
    // Delegate مخصص لإصدار الفاتورة عند اكتمال الطلب
    public delegate void OrderNotificationHandler(OrderRecord completedOrder);

    public partial class Form1 : Form
    {
        #region 1. الحالة والأحداث
        private OrderState _currentOrderState;

        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public OrderState CurrentOrderState
        {
            get => _currentOrderState;
            set
            {
                _currentOrderState = value;
                UpdateOrderStateUI();
            }
        }

        public event OrderNotificationHandler? OrderReadyEvent;
        #endregion

        #region 2. المتغيرات وأدوات الواجهة
        private string currentCashierName = "كاشير الوسية";
        private UserRole currentUserRole;
        private int orderCounter = 1001;
        private string activeCategoryFilter = "الكل";
        private SqlServerOrderStore orderDatabase = null!;
        private long currentSessionId;

        private readonly List<MenuItemData> allMenuItems = new List<MenuItemData>();
        private readonly List<OrderRecord> dailyOrders = new List<OrderRecord>();
        private readonly List<decimal> cartPrices = new List<decimal>();
        private decimal subtotalAmount = 0;
        private decimal discountPercent = 0;

        private MenuStrip menuStrip = null!;
        private ToolStrip filterToolStrip = null!;
        private ToolStripTextBox txtSearch = null!;
        private Panel pnlHeader = null!, pnlLeftMenu = null!, pnlCenterCustom = null!, pnlRightCart = null!;
        private Label lblStatusBadge = null!, lblCashierInfo = null!, lblSelectedItem = null!, lblItemPrice = null!, lblLivePrice = null!;
        private Label lblSubtotal = null!, lblDiscountInfo = null!, lblTotal = null!, lblTableNum = null!;
        private ComboBox cmbViewMode = null!;
        private ListView lvMenu = null!;
        private ImageList imgListLarge = null!, imgListSmall = null!;
        private PictureBox picPreview = null!, picLogo = null!;
        private RadioButton rbSmall = null!, rbMedium = null!, rbLarge = null!;
        private RadioButton rbDineIn = null!, rbTakeaway = null!;
        private CheckBox chkExtraShot = null!, chkCaramel = null!, chkWhippedCream = null!, chkAlmondMilk = null!;
        private NumericUpDown nudQuantity = null!, nudTableNumber = null!;
        private TextBox txtCustomerName = null!, txtPromoCode = null!;
        private ListBox lstCart = null!;
        private ContextMenuStrip cartContextMenu = null!;
        private Button btnAddToCart = null!, btnApplyPromo = null!, btnStartPrep = null!, btnMarkReady = null!, btnNewOrder = null!;
        #endregion

        #region 3. التهيئة وتسجيل الدخول
        public Form1()
        {
            InitializeComponent();

            try
            {
                orderDatabase = new SqlServerOrderStore();
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    $"تعذر الاتصال بـ SQL Server أو إنشاء قاعدة البيانات. تأكد من تشغيل السيرفر وصلاحية حساب Windows لإنشاء قاعدة البيانات.\n\n{ex.Message}",
                    "تعذر الاتصال بقاعدة البيانات", MessageBoxButtons.OK, MessageBoxIcon.Error);
                Environment.Exit(1);
                return;
            }

            using (LoginForm login = new LoginForm(AppPaths.Logo, orderDatabase))
            {
                if (login.ShowDialog() != DialogResult.OK)
                {
                    Environment.Exit(0);
                    return;
                }
                currentCashierName = login.CashierName;
                currentUserRole = login.AuthenticatedRole;
            }

            try
            {
                currentSessionId = orderDatabase.StartSession(currentCashierName, currentUserRole);
                dailyOrders.AddRange(orderDatabase.LoadOrdersForDate(DateTime.Today));
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    $"تم تسجيل الدخول، لكن تعذر بدء أو تحميل جلسة العمل من SQL Server.\n\n{ex.Message}",
                    "تعذر تسجيل الجلسة", MessageBoxButtons.OK, MessageBoxIcon.Error);
                Environment.Exit(1);
                return;
            }
            if (dailyOrders.Count > 0)
                orderCounter = dailyOrders.Max(order => order.OrderNumber) + 1;

            SetupAlWasiaUI();
            InitializeMenuData();
            PopulateMenuListView();

            this.OrderReadyEvent += ShowReceiptDialog;
            this.CurrentOrderState = OrderState.Waiting;
            this.FormClosing += Form1_FormClosing;
        }

        private void Form1_FormClosing(object? sender, FormClosingEventArgs e)
        {
            if (currentSessionId <= 0) return;
            try
            {
                orderDatabase.EndSession(currentSessionId);
                currentSessionId = 0;
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    $"تعذر تسجيل وقت الخروج في SQL Server.\n\n{ex.Message}",
                    "تنبيه تسجيل الخروج", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }
        #endregion

        #region 4. بناء الواجهة
        private void SetupAlWasiaUI()
        {
            this.Size = new Size(1380, 880);
            this.MinimumSize = new Size(1180, 720);
            this.StartPosition = FormStartPosition.CenterScreen;
            this.BackColor = AppTheme.BgBlack;
            this.ForeColor = AppTheme.TextLight;
            this.Font = new Font("Segoe UI", 10F);
            this.RightToLeft = RightToLeft.Yes;

            // --- 1. MenuStrip علوي ---
            menuStrip = new MenuStrip
            {
                BackColor = Color.FromArgb(12, 11, 10),
                ForeColor = AppTheme.GoldMain,
                Font = new Font("Segoe UI", 9.5F, FontStyle.Bold)
            };

            var fileMenu = new ToolStripMenuItem("ملف");
            fileMenu.DropDownItems.Add("طلب جديد", null, (s, e) => ResetOrder());
            fileMenu.DropDownItems.Add(new ToolStripSeparator());
            fileMenu.DropDownItems.Add("خروج", null, (s, e) => this.Close());

            var viewMenuBtn = new ToolStripMenuItem(" عرض المنيو الكامل");
            viewMenuBtn.Click += (s, e) => ShowFullMenuImage();

            var historyBtn = new ToolStripMenuItem(" سجل طلبات اليوم");
            historyBtn.Click += (s, e) => ShowDailyHistory();

            var adminMenu = new ToolStripMenuItem("إدارة")
            {
                Visible = currentUserRole == UserRole.Admin
            };
            adminMenu.DropDownItems.Add("سجل الدخول والخروج", null, (s, e) => ShowLoginSessionHistory());

            var aboutMenu = new ToolStripMenuItem("عن الوسية");
            aboutMenu.Click += (s, e) => MessageBox.Show(
                $"الوسية كافيه — AL-WASIA COFFEE SHOP\n\"مذاق استثنائي ... في كل كوب\"\n\nأكواد الخصم المتاحة:\n{PromoCodes.AvailableCodesText}",
                "عن النظام", MessageBoxButtons.OK, MessageBoxIcon.Information);

            menuStrip.Items.AddRange(new ToolStripItem[] { fileMenu, viewMenuBtn, historyBtn, adminMenu, aboutMenu });
            this.MainMenuStrip = menuStrip;

            // --- 2. Header Panel ---
            pnlHeader = new Panel { Dock = DockStyle.Top, Height = 92, BackColor = AppTheme.PanelDark, Padding = new Padding(20, 8, 20, 8) };

            picLogo = new PictureBox
            {
                Dock = DockStyle.Right,
                Width = 92,
                SizeMode = PictureBoxSizeMode.Zoom,
                BackColor = Color.Transparent,
                Image = ImageHelper.LoadImageKeepAspect(AppPaths.Logo, "لوجو\nالوسية", 92, 76)
            };

            Panel pnlBrand = new Panel { Dock = DockStyle.Right, Width = 430, Padding = new Padding(0, 4, 12, 4) };
            Label lblBrand = new Label
            {
                Text = "الوسية | AL-WASIA COFFEE SHOP",
                Font = new Font("Segoe UI", 16.5F, FontStyle.Bold),
                ForeColor = AppTheme.GoldMain,
                Dock = DockStyle.Top,
                Height = 36,
                TextAlign = ContentAlignment.MiddleRight
            };
            Label lblSlogan = new Label
            {
                Text = "مذاق استثنائي ... في كل كوب  •  Good Coffee, Good Mood",
                Font = new Font("Segoe UI", 9.5F, FontStyle.Italic),
                ForeColor = AppTheme.TextMuted,
                Dock = DockStyle.Bottom,
                Height = 24,
                TextAlign = ContentAlignment.MiddleRight
            };
            pnlBrand.Controls.Add(lblBrand);
            pnlBrand.Controls.Add(lblSlogan);

            Panel pnlStatusWrap = new Panel { Dock = DockStyle.Left, Width = 330 };
            lblStatusBadge = new Label
            {
                Dock = DockStyle.Top,
                Height = 42,
                TextAlign = ContentAlignment.MiddleCenter,
                Font = new Font("Segoe UI", 10.5F, FontStyle.Bold)
            };
            lblCashierInfo = new Label
            {
                Text = $"👤 {RoleDisplayName(currentUserRole)}: {currentCashierName}   |   طلب رقم #{orderCounter}",
                Dock = DockStyle.Bottom,
                Height = 26,
                ForeColor = AppTheme.GoldMain,
                Font = new Font("Segoe UI", 9.5F, FontStyle.Bold),
                TextAlign = ContentAlignment.MiddleCenter
            };
            pnlStatusWrap.Controls.Add(lblStatusBadge);
            pnlStatusWrap.Controls.Add(lblCashierInfo);

            pnlHeader.Controls.Add(pnlBrand);
            pnlHeader.Controls.Add(picLogo);
            pnlHeader.Controls.Add(pnlStatusWrap);

            // --- 3. السلة وبيانات العميل والفاتورة ---
            pnlRightCart = new Panel { Dock = DockStyle.Left, Width = 360, BackColor = AppTheme.PanelDark, Padding = new Padding(14) };

            Label lblCartTitle = new Label
            {
                Text = "🧾 فاتورة الطلب الحالي",
                Font = new Font("Segoe UI", 12.5F, FontStyle.Bold),
                ForeColor = AppTheme.GoldMain,
                Dock = DockStyle.Top,
                Height = 32
            };

            Panel pnlCustomerInfo = new Panel { Dock = DockStyle.Top, Height = 108, BackColor = AppTheme.CardDark, Padding = new Padding(10) };
            Label lblCust = new Label { Text = "اسم العميل:", Location = new Point(245, 12), AutoSize = true, ForeColor = AppTheme.GoldMain, Font = new Font("Segoe UI", 9.5F, FontStyle.Bold) };
            txtCustomerName = new TextBox
            {
                Location = new Point(12, 10),
                Width = 225,
                BackColor = AppTheme.BgBlack,
                ForeColor = AppTheme.TextLight,
                BorderStyle = BorderStyle.FixedSingle,
                PlaceholderText = "عميل نقدي..."
            };

            rbDineIn = new RadioButton { Text = "صالة (Dine-in)", Location = new Point(205, 44), AutoSize = true, ForeColor = AppTheme.TextLight, Checked = true };
            rbTakeaway = new RadioButton { Text = "تيك أواي", Location = new Point(105, 44), AutoSize = true, ForeColor = AppTheme.TextLight };
            rbDineIn.CheckedChanged += OrderType_CheckedChanged;
            rbTakeaway.CheckedChanged += OrderType_CheckedChanged;

            lblTableNum = new Label { Text = "رقم الطاولة:", Location = new Point(240, 76), AutoSize = true, ForeColor = AppTheme.GoldMain, Font = new Font("Segoe UI", 9.5F, FontStyle.Bold) };
            nudTableNumber = new NumericUpDown
            {
                Minimum = 1,
                Maximum = 50,
                Value = 1,
                Location = new Point(150, 73),
                Width = 80,
                BackColor = AppTheme.BgBlack,
                ForeColor = AppTheme.GoldMain,
                Font = new Font("Segoe UI", 10F, FontStyle.Bold)
            };

            pnlCustomerInfo.Controls.AddRange(new Control[] { lblCust, txtCustomerName, rbDineIn, rbTakeaway, lblTableNum, nudTableNumber });

            cartContextMenu = new ContextMenuStrip();
            cartContextMenu.Items.Add("حذف الصنف المحدد", null, RemoveSelectedCartItem);
            cartContextMenu.Items.Add("تفريغ السلة بالكامل", null, (s, e) => ResetOrder());

            lstCart = new ListBox
            {
                Dock = DockStyle.Fill,
                BackColor = AppTheme.BgBlack,
                ForeColor = AppTheme.TextLight,
                BorderStyle = BorderStyle.FixedSingle,
                Font = new Font("Segoe UI", 9.5F),
                ContextMenuStrip = cartContextMenu
            };

            Panel pnlCartBottom = new Panel { Dock = DockStyle.Bottom, Height = 290, Padding = new Padding(0, 8, 0, 0) };

            Panel pnlPromo = new Panel { Dock = DockStyle.Top, Height = 36 };
            txtPromoCode = new TextBox
            {
                Dock = DockStyle.Fill,
                BackColor = AppTheme.BgBlack,
                ForeColor = AppTheme.GoldMain,
                BorderStyle = BorderStyle.FixedSingle,
                PlaceholderText = "كود خصم (مثل WASIA10)"
            };
            btnApplyPromo = UiFactory.CreateStyledButton("تطبيق", Color.FromArgb(65, 58, 50), AppTheme.GoldMain);
            btnApplyPromo.Dock = DockStyle.Left;
            btnApplyPromo.Width = 80;
            btnApplyPromo.Height = 30;
            btnApplyPromo.Click += BtnApplyPromo_Click;
            pnlPromo.Controls.Add(txtPromoCode);
            pnlPromo.Controls.Add(btnApplyPromo);

            lblSubtotal = new Label { Text = "المجموع: 0.00 EGP", Dock = DockStyle.Top, Height = 24, ForeColor = AppTheme.TextMuted, TextAlign = ContentAlignment.MiddleCenter };
            lblDiscountInfo = new Label { Text = "الخصم: 0.00 EGP", Dock = DockStyle.Top, Height = 24, ForeColor = Color.FromArgb(74, 222, 128), TextAlign = ContentAlignment.MiddleCenter, Visible = false };
            lblTotal = new Label
            {
                Text = "الإجمالي: 0.00 EGP",
                Font = new Font("Segoe UI", 14F, FontStyle.Bold),
                ForeColor = AppTheme.GoldMain,
                Dock = DockStyle.Top,
                Height = 36,
                TextAlign = ContentAlignment.MiddleCenter
            };

            btnStartPrep = UiFactory.CreateStyledButton("🔥 بدء التحضير", Color.FromArgb(194, 102, 10), Color.White);
            btnStartPrep.Dock = DockStyle.Top;
            btnStartPrep.Click += BtnStartPrep_Click;

            btnMarkReady = UiFactory.CreateStyledButton("✔ تجهيز الطلب وإصدار الفاتورة", Color.FromArgb(21, 128, 61), Color.White);
            btnMarkReady.Dock = DockStyle.Top;
            btnMarkReady.Click += BtnMarkReady_Click;

            btnNewOrder = UiFactory.CreateStyledButton("🔄 طلب جديد", Color.FromArgb(55, 50, 45), AppTheme.GoldMain);
            btnNewOrder.Dock = DockStyle.Top;
            btnNewOrder.Click += (s, e) => ResetOrder();

            pnlCartBottom.Controls.Add(btnNewOrder);
            pnlCartBottom.Controls.Add(UiFactory.CreateSpacer(7));
            pnlCartBottom.Controls.Add(btnMarkReady);
            pnlCartBottom.Controls.Add(UiFactory.CreateSpacer(7));
            pnlCartBottom.Controls.Add(btnStartPrep);
            pnlCartBottom.Controls.Add(UiFactory.CreateSpacer(5));
            pnlCartBottom.Controls.Add(lblTotal);
            pnlCartBottom.Controls.Add(lblDiscountInfo);
            pnlCartBottom.Controls.Add(lblSubtotal);
            pnlCartBottom.Controls.Add(UiFactory.CreateSpacer(6));
            pnlCartBottom.Controls.Add(pnlPromo);

            pnlRightCart.Controls.Add(lstCart);
            pnlRightCart.Controls.Add(UiFactory.CreateSpacer(8));
            pnlRightCart.Controls.Add(pnlCustomerInfo);
            pnlRightCart.Controls.Add(lblCartTitle);
            pnlRightCart.Controls.Add(pnlCartBottom);

            // --- 4. تخصيص الطلب (الوسط) ---
            pnlCenterCustom = new Panel { Dock = DockStyle.Left, Width = 380, BackColor = AppTheme.BgBlack, Padding = new Padding(14), AutoScroll = true };

            picPreview = new PictureBox
            {
                Dock = DockStyle.Top,
                Height = 290,
                BackColor = AppTheme.PanelDark,
                SizeMode = PictureBoxSizeMode.StretchImage,
                BorderStyle = BorderStyle.FixedSingle,
                Image = ImageHelper.CreatePlaceholderBitmap(350, 290, "معاينة صورة\nالمشروب المختار")
            };

            lblSelectedItem = new Label
            {
                Text = "اختر مشروبك من المنيو",
                Font = new Font("Segoe UI", 13.5F, FontStyle.Bold),
                ForeColor = AppTheme.GoldMain,
                Dock = DockStyle.Top,
                Height = 34,
                TextAlign = ContentAlignment.MiddleCenter
            };

            lblItemPrice = new Label
            {
                Text = "السعر الأساسي: -- EGP",
                ForeColor = AppTheme.TextMuted,
                Dock = DockStyle.Top,
                Height = 24,
                TextAlign = ContentAlignment.MiddleCenter
            };

            GroupBox grpSize = new GroupBox { Text = "اختر الحجم", ForeColor = AppTheme.GoldMain, Dock = DockStyle.Top, Height = 102, Padding = new Padding(8) };
            rbSmall = new RadioButton { Text = "صغير (السعر الأساسي)", Location = new Point(25, 24), AutoSize = true, ForeColor = AppTheme.TextLight, Checked = true };
            rbMedium = new RadioButton { Text = "وسط (+15 EGP)", Location = new Point(25, 48), AutoSize = true, ForeColor = AppTheme.TextLight };
            rbLarge = new RadioButton { Text = "كبير (+25 EGP)", Location = new Point(25, 72), AutoSize = true, ForeColor = AppTheme.TextLight };
            rbSmall.CheckedChanged += Customization_Changed;
            rbMedium.CheckedChanged += Customization_Changed;
            rbLarge.CheckedChanged += Customization_Changed;
            grpSize.Controls.AddRange(new Control[] { rbSmall, rbMedium, rbLarge });

            GroupBox grpAddons = new GroupBox { Text = "إضافات اختيارية", ForeColor = AppTheme.GoldMain, Dock = DockStyle.Top, Height = 128, Padding = new Padding(8) };
            chkExtraShot = new CheckBox { Text = "إكسترا شوت إسبريسو (+15 EGP)", Location = new Point(25, 24), AutoSize = true, ForeColor = AppTheme.TextLight };
            chkCaramel = new CheckBox { Text = "صوص كراميل (+10 EGP)", Location = new Point(25, 48), AutoSize = true, ForeColor = AppTheme.TextLight };
            chkWhippedCream = new CheckBox { Text = "كريمة مخفوقة (+15 EGP)", Location = new Point(25, 72), AutoSize = true, ForeColor = AppTheme.TextLight };
            chkAlmondMilk = new CheckBox { Text = "حليب لوز (+20 EGP)", Location = new Point(25, 96), AutoSize = true, ForeColor = AppTheme.TextLight };
            chkExtraShot.CheckedChanged += Customization_Changed;
            chkCaramel.CheckedChanged += Customization_Changed;
            chkWhippedCream.CheckedChanged += Customization_Changed;
            chkAlmondMilk.CheckedChanged += Customization_Changed;
            grpAddons.Controls.AddRange(new Control[] { chkExtraShot, chkCaramel, chkWhippedCream, chkAlmondMilk });

            Panel pnlQty = new Panel { Dock = DockStyle.Top, Height = 44, Padding = new Padding(0, 6, 0, 0) };
            Label lblQty = new Label { Text = "الكمية:", AutoSize = true, Location = new Point(240, 12), ForeColor = AppTheme.TextLight, Font = new Font("Segoe UI", 10F, FontStyle.Bold) };
            nudQuantity = new NumericUpDown
            {
                Minimum = 1,
                Maximum = 20,
                Value = 1,
                Location = new Point(115, 9),
                Width = 105,
                BackColor = AppTheme.PanelDark,
                ForeColor = AppTheme.GoldMain,
                Font = new Font("Segoe UI", 11F, FontStyle.Bold)
            };
            nudQuantity.ValueChanged += Customization_Changed;
            pnlQty.Controls.Add(lblQty);
            pnlQty.Controls.Add(nudQuantity);

            lblLivePrice = new Label
            {
                Text = "السعر المحسوب: -- EGP",
                Font = new Font("Segoe UI", 11.5F, FontStyle.Bold),
                ForeColor = Color.FromArgb(74, 222, 128),
                Dock = DockStyle.Top,
                Height = 30,
                TextAlign = ContentAlignment.MiddleCenter
            };

            btnAddToCart = UiFactory.CreateStyledButton("➕ إضافة للطلب", AppTheme.GoldMain, AppTheme.BgBlack);
            btnAddToCart.Dock = DockStyle.Top;
            btnAddToCart.Height = 44;
            btnAddToCart.Click += BtnAddToCart_Click;

            pnlCenterCustom.Controls.Add(btnAddToCart);
            pnlCenterCustom.Controls.Add(UiFactory.CreateSpacer(6));
            pnlCenterCustom.Controls.Add(lblLivePrice);
            pnlCenterCustom.Controls.Add(pnlQty);
            pnlCenterCustom.Controls.Add(UiFactory.CreateSpacer(6));
            pnlCenterCustom.Controls.Add(grpAddons);
            pnlCenterCustom.Controls.Add(UiFactory.CreateSpacer(6));
            pnlCenterCustom.Controls.Add(grpSize);
            pnlCenterCustom.Controls.Add(lblItemPrice);
            pnlCenterCustom.Controls.Add(lblSelectedItem);
            pnlCenterCustom.Controls.Add(picPreview);

            // --- 5. قائمة المشروبات + البحث والفلترة ---
            pnlLeftMenu = new Panel { Dock = DockStyle.Fill, BackColor = AppTheme.BgBlack, Padding = new Padding(14) };

            Panel pnlMenuTop = new Panel { Dock = DockStyle.Top, Height = 38 };
            Label lblMenuTitle = new Label
            {
                Text = "📋 منيو المشروبات (Drinks Menu)",
                Font = new Font("Segoe UI", 12.5F, FontStyle.Bold),
                ForeColor = AppTheme.GoldMain,
                Dock = DockStyle.Right,
                AutoSize = true
            };

            cmbViewMode = new ComboBox
            {
                Dock = DockStyle.Left,
                Width = 135,
                DropDownStyle = ComboBoxStyle.DropDownList,
                BackColor = AppTheme.PanelDark,
                ForeColor = AppTheme.GoldMain
            };
            cmbViewMode.Items.AddRange(new string[] { "LargeIcon", "Tile", "Details" });
            cmbViewMode.SelectedIndex = 0;
            cmbViewMode.SelectedIndexChanged += CmbViewMode_SelectedIndexChanged;
            pnlMenuTop.Controls.Add(lblMenuTitle);
            pnlMenuTop.Controls.Add(cmbViewMode);

            filterToolStrip = new ToolStrip
            {
                Dock = DockStyle.Top,
                BackColor = AppTheme.CardDark,
                ForeColor = AppTheme.GoldMain,
                GripStyle = ToolStripGripStyle.Hidden,
                Padding = new Padding(4)
            };

            var lblSearch = new ToolStripLabel("🔍 بحث:") { ForeColor = AppTheme.GoldMain, Font = new Font("Segoe UI", 9.5F, FontStyle.Bold) };
            txtSearch = new ToolStripTextBox
            {
                Width = 135,
                BackColor = AppTheme.BgBlack,
                ForeColor = AppTheme.TextLight,
                BorderStyle = BorderStyle.FixedSingle
            };
            txtSearch.TextChanged += (s, e) => PopulateMenuListView();

            filterToolStrip.Items.Add(lblSearch);
            filterToolStrip.Items.Add(txtSearch);
            filterToolStrip.Items.Add(new ToolStripSeparator());

            var filterNames = new List<string> { "الكل" };
            filterNames.AddRange(MenuCatalog.Categories);

            foreach (var cat in filterNames)
            {
                var btnCat = new ToolStripButton(cat)
                {
                    ForeColor = cat == "الكل" ? AppTheme.GoldMain : AppTheme.TextLight,
                    Font = new Font("Segoe UI", 8.8F, FontStyle.Bold)
                };
                btnCat.Click += (s, e) =>
                {
                    activeCategoryFilter = cat;
                    foreach (ToolStripItem item in filterToolStrip.Items)
                        if (item is ToolStripButton b) b.ForeColor = (b.Text == cat) ? AppTheme.GoldMain : AppTheme.TextLight;
                    PopulateMenuListView();
                };
                filterToolStrip.Items.Add(btnCat);
            }

            imgListLarge = new ImageList { ImageSize = new Size(145, 145), ColorDepth = ColorDepth.Depth32Bit };
            imgListSmall = new ImageList { ImageSize = new Size(48, 48), ColorDepth = ColorDepth.Depth32Bit };

            lvMenu = new ListView
            {
                Dock = DockStyle.Fill,
                BackColor = AppTheme.PanelDark,
                ForeColor = AppTheme.GoldMain,
                BorderStyle = BorderStyle.FixedSingle,
                View = View.LargeIcon,
                ShowGroups = true,
                MultiSelect = false,
                FullRowSelect = true,
                LargeImageList = imgListLarge,
                SmallImageList = imgListSmall,
                Font = new Font("Segoe UI", 11F, FontStyle.Bold)
            };
            lvMenu.Columns.Add("المشروب", 240);
            lvMenu.Columns.Add("السعر", 120);
            lvMenu.SelectedIndexChanged += LvMenu_SelectedIndexChanged;

            pnlLeftMenu.Controls.Add(lvMenu);
            pnlLeftMenu.Controls.Add(UiFactory.CreateSpacer(6));
            pnlLeftMenu.Controls.Add(filterToolStrip);
            pnlLeftMenu.Controls.Add(pnlMenuTop);

            this.Controls.Add(pnlLeftMenu);
            this.Controls.Add(pnlCenterCustom);
            this.Controls.Add(pnlRightCart);
            this.Controls.Add(pnlHeader);
            this.Controls.Add(menuStrip);
        }
        #endregion

        #region 5. تحميل المنيو
        private void InitializeMenuData()
        {
            foreach (var cat in MenuCatalog.Categories)
                lvMenu.Groups.Add(new ListViewGroup(cat, MenuCatalog.CategoryHeaders[cat]));

            foreach (var item in MenuCatalog.GetAll())
            {
                allMenuItems.Add(item);
                imgListLarge.Images.Add(item.Name, ImageHelper.LoadImageFillFrame(item.ImagePath, $"صورة\n{item.Name}", 145, 145));
                imgListSmall.Images.Add(item.Name, ImageHelper.LoadImageFillFrame(item.ImagePath, item.Name, 48, 48));
            }
        }

        private void PopulateMenuListView()
        {
            string query = txtSearch.Text.Trim();
            lvMenu.BeginUpdate();
            lvMenu.Items.Clear();

            foreach (var itemData in allMenuItems)
            {
                bool matchCategory = (activeCategoryFilter == "الكل" || itemData.Category == activeCategoryFilter);
                bool matchSearch = string.IsNullOrEmpty(query) || itemData.Name.Contains(query, StringComparison.OrdinalIgnoreCase);

                if (matchCategory && matchSearch)
                {
                    var lvItem = new ListViewItem(itemData.Name, itemData.Name)
                    {
                        Group = lvMenu.Groups[itemData.Category],
                        ForeColor = AppTheme.GoldMain,
                        Tag = itemData
                    };
                    lvItem.SubItems.Add($"{itemData.BasePrice} EGP");
                    lvMenu.Items.Add(lvItem);
                }
            }
            lvMenu.EndUpdate();
        }
        #endregion

        #region 6. منطق الطلبات والحسابات
        private void UpdateOrderStateUI()
        {
            switch (_currentOrderState)
            {
                case OrderState.Waiting:
                    lblStatusBadge.Text = "● الحالة: قيد الانتظار (Waiting)";
                    lblStatusBadge.BackColor = Color.FromArgb(55, 50, 45);
                    lblStatusBadge.ForeColor = AppTheme.GoldMain;
                    this.Text = "الوسية كافيه (AL-WASIA) - قيد الانتظار";
                    break;
                case OrderState.Preparing:
                    lblStatusBadge.Text = " الحالة: جاري التحضير (Preparing...)";
                    lblStatusBadge.BackColor = Color.FromArgb(194, 102, 10);
                    lblStatusBadge.ForeColor = Color.White;
                    this.Text = "الوسية كافيه (AL-WASIA) - جاري التحضير";
                    break;
                case OrderState.Ready:
                    lblStatusBadge.Text = "✔ الحالة: الطلب جاهز للاستلام (Ready)";
                    lblStatusBadge.BackColor = Color.FromArgb(21, 128, 61);
                    lblStatusBadge.ForeColor = Color.White;
                    this.Text = "الوسية كافيه (AL-WASIA) - الطلب جاهز!";
                    break;
            }
        }

        private void OrderType_CheckedChanged(object? sender, EventArgs e)
        {
            bool isDineIn = rbDineIn.Checked;
            lblTableNum.Visible = isDineIn;
            nudTableNumber.Visible = isDineIn;
        }

        private void CmbViewMode_SelectedIndexChanged(object? sender, EventArgs e)
        {
            lvMenu.View = cmbViewMode.Text switch
            {
                "Tile" => View.Tile,
                "Details" => View.Details,
                _ => View.LargeIcon
            };
        }

        private void LvMenu_SelectedIndexChanged(object? sender, EventArgs e)
        {
            if (lvMenu.SelectedItems.Count == 0) return;

            var data = (MenuItemData)lvMenu.SelectedItems[0].Tag!;
            lblSelectedItem.Text = data.Name;
            lblItemPrice.Text = $"السعر الأساسي: {data.BasePrice} EGP";

            picPreview.Image?.Dispose();
            picPreview.Image = ImageHelper.LoadImageFillFrame(data.ImagePath, $"صورة {data.Name}", picPreview.Width, picPreview.Height);

            UpdateLivePrice();
        }

        private void Customization_Changed(object? sender, EventArgs e) => UpdateLivePrice();

        private decimal CalculateCurrentSelectionTotal()
        {
            if (lvMenu.SelectedItems.Count == 0) return 0;
            var data = (MenuItemData)lvMenu.SelectedItems[0].Tag!;
            decimal unitPrice = data.BasePrice;

            if (rbMedium.Checked) unitPrice += 15;
            else if (rbLarge.Checked) unitPrice += 25;

            if (chkExtraShot.Checked) unitPrice += 15;
            if (chkCaramel.Checked) unitPrice += 10;
            if (chkWhippedCream.Checked) unitPrice += 15;
            if (chkAlmondMilk.Checked) unitPrice += 20;

            return unitPrice * (int)nudQuantity.Value;
        }

        private void UpdateLivePrice()
        {
            if (lvMenu.SelectedItems.Count == 0)
            {
                lblLivePrice.Text = "السعر المحسوب: -- EGP";
                return;
            }
            lblLivePrice.Text = $"السعر المحسوب: {CalculateCurrentSelectionTotal():0.00} EGP";
        }

        private void BtnAddToCart_Click(object? sender, EventArgs e)
        {
            if (lvMenu.SelectedItems.Count == 0)
            {
                MessageBox.Show("من فضلك اختر مشروباً من المنيو أولاً.", "تنبيه", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            var data = (MenuItemData)lvMenu.SelectedItems[0].Tag!;
            string sizeText = rbLarge.Checked ? "كبير" : (rbMedium.Checked ? "وسط" : "صغير");

            List<string> addons = new List<string>();
            if (chkExtraShot.Checked) addons.Add("إكسترا شوت");
            if (chkCaramel.Checked) addons.Add("كراميل");
            if (chkWhippedCream.Checked) addons.Add("كريمة");
            if (chkAlmondMilk.Checked) addons.Add("حليب لوز");

            int qty = (int)nudQuantity.Value;
            decimal lineTotal = CalculateCurrentSelectionTotal();

            string addonsStr = addons.Count > 0 ? $" [{string.Join("، ", addons)}]" : "";
            lstCart.Items.Add($"{qty}x {data.Name} ({sizeText}){addonsStr} — {lineTotal} EGP");
            cartPrices.Add(lineTotal);
            subtotalAmount += lineTotal;

            UpdateCartTotals();

            nudQuantity.Value = 1;
            chkExtraShot.Checked = chkCaramel.Checked = chkWhippedCream.Checked = chkAlmondMilk.Checked = false;
            UpdateLivePrice();
        }

        private void RemoveSelectedCartItem(object? sender, EventArgs e)
        {
            int idx = lstCart.SelectedIndex;
            if (idx >= 0)
            {
                subtotalAmount -= cartPrices[idx];
                cartPrices.RemoveAt(idx);
                lstCart.Items.RemoveAt(idx);
                UpdateCartTotals();
            }
        }

        private void BtnApplyPromo_Click(object? sender, EventArgs e)
        {
            if (PromoCodes.TryGetDiscount(txtPromoCode.Text, out decimal percent))
            {
                discountPercent = percent;
                UpdateCartTotals();
                MessageBox.Show($"تم تفعيل خصم {discountPercent}% بنجاح!", "✔ كود خصم", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            else
            {
                discountPercent = 0;
                UpdateCartTotals();
                MessageBox.Show($"كود الخصم غير صحيح.\nالأكواد المتاحة: {PromoCodes.AvailableCodesText}", "تنبيه", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        private void UpdateCartTotals()
        {
            decimal discountValue = subtotalAmount * (discountPercent / 100m);
            decimal finalTotal = subtotalAmount - discountValue;

            lblSubtotal.Text = $"المجموع: {subtotalAmount:0.00} EGP";
            lblDiscountInfo.Visible = discountPercent > 0;
            lblDiscountInfo.Text = $"الخصم ({discountPercent}%): -{discountValue:0.00} EGP";
            lblTotal.Text = $"الإجمالي: {finalTotal:0.00} EGP";
        }

        private void BtnStartPrep_Click(object? sender, EventArgs e)
        {
            if (lstCart.Items.Count == 0)
            {
                MessageBox.Show("السلة فارغة! أضف مشروبات أولاً.", "تنبيه", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            this.CurrentOrderState = OrderState.Preparing;
        }

        private void BtnMarkReady_Click(object? sender, EventArgs e)
        {
            if (lstCart.Items.Count == 0)
            {
                MessageBox.Show("لا يوجد طلب لتجهيزه.", "تنبيه", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            decimal discountVal = subtotalAmount * (discountPercent / 100m);
            var record = new OrderRecord
            {
                OrderNumber = orderCounter,
                OrderTime = DateTime.Now,
                CashierName = currentCashierName,
                CustomerName = string.IsNullOrWhiteSpace(txtCustomerName.Text) ? "عميل نقدي" : txtCustomerName.Text.Trim(),
                OrderType = rbDineIn.Checked ? $"صالة — طاولة {nudTableNumber.Value}" : "تيك أواي",
                Subtotal = subtotalAmount,
                DiscountAmount = discountVal,
                FinalTotal = subtotalAmount - discountVal
            };

            foreach (var item in lstCart.Items)
                record.Items.Add(item.ToString()!);

            try
            {
                orderDatabase.SaveOrder(record, currentSessionId);
            }
            catch (Exception ex)
            {
                this.CurrentOrderState = OrderState.Preparing;
                MessageBox.Show($"تعذر حفظ الطلب في قاعدة البيانات. لم يتم إنهاء الطلب.\n\n{ex.Message}",
                    "خطأ في حفظ الطلب", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            dailyOrders.Add(record);
            this.CurrentOrderState = OrderState.Ready;
            OrderReadyEvent?.Invoke(record);

            orderCounter++;
            ResetOrder();
        }

        private void ResetOrder()
        {
            lstCart.Items.Clear();
            cartPrices.Clear();
            subtotalAmount = 0;
            discountPercent = 0;
            txtPromoCode.Clear();
            txtCustomerName.Clear();
            UpdateCartTotals();
            lblCashierInfo.Text = $"👤 {RoleDisplayName(currentUserRole)}: {currentCashierName}   |   طلب رقم #{orderCounter}";
            this.CurrentOrderState = OrderState.Waiting;
        }
        #endregion

        #region 7. النوافذ الفرعية
        private void ShowReceiptDialog(OrderRecord order)
        {
            using (ReceiptForm receipt = new ReceiptForm(order, AppPaths.Logo))
                receipt.ShowDialog(this);
        }

        private void ShowDailyHistory()
        {
            using (HistoryForm history = new HistoryForm(dailyOrders))
                history.ShowDialog(this);
        }

        private void ShowLoginSessionHistory()
        {
            if (currentUserRole != UserRole.Admin)
            {
                MessageBox.Show("سجل الدخول والخروج متاح للمدير فقط.", "صلاحيات غير كافية",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            try
            {
                using var history = new LoginSessionForm(orderDatabase.LoadLoginSessions());
                history.ShowDialog(this);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"تعذر تحميل سجل الجلسات.\n\n{ex.Message}", "خطأ",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private static string RoleDisplayName(UserRole role) => role switch
        {
            UserRole.Admin => "المدير",
            UserRole.Barista => "الباريستا",
            _ => "الكاشير"
        };

        private void ShowFullMenuImage()
        {
            Form menuForm = new Form
            {
                Text = "منيو كافيه الوسية — AL-WASIA",
                Size = new Size(600, 850),
                StartPosition = FormStartPosition.CenterParent,
                BackColor = AppTheme.BgBlack
            };
            PictureBox picMenu = new PictureBox
            {
                Dock = DockStyle.Fill,
                SizeMode = PictureBoxSizeMode.Zoom,
                Image = ImageHelper.LoadImageKeepAspect(AppPaths.FullMenu, "صورة المنيو الكامل", 540, 780)
            };
            menuForm.Controls.Add(picMenu);
            menuForm.ShowDialog(this);
        }
        #endregion
    }
}
using Messenger.Services;

namespace Messenger.Forms
{
    public class RegisterForm : Form
    {
        private Panel panelMain = null!;
        private TextBox txtUsername = null!, txtDisplayName = null!, txtPassword = null!, txtConfirm = null!, txtServerUrl = null!;
        private Label lblError = null!;

        public RegisterForm()
        {
            InitializeComponent();
        }

        private void InitializeComponent()
        {
            this.Text = "Messenger — Регистрация";
            this.Size = new Size(460, 750);
            this.StartPosition = FormStartPosition.CenterScreen;
            this.FormBorderStyle = FormBorderStyle.FixedSingle;
            this.MaximizeBox = false;
            this.BackColor = Color.FromArgb(18, 18, 30);
            this.Font = new Font("Segoe UI", 10f);

            panelMain = new Panel
            {
                Size = new Size(380, 650),
                Location = new Point(40, 50),
                BackColor = Color.FromArgb(28, 28, 46)
            };
            panelMain.Paint += (s, e) =>
            {
                using var pen = new Pen(Color.FromArgb(50, 50, 80), 1);
                e.Graphics.DrawRectangle(pen, 0, 0, panelMain.Width - 1, panelMain.Height - 1);
            };

            var lblTitle = new Label
            {
                Text = "💬 Messenger",
                Font = new Font("Segoe UI", 22f, FontStyle.Bold),
                ForeColor = Color.FromArgb(120, 100, 255),
                AutoSize = true,
                Location = new Point(90, 22)
            };
            var lblSub = new Label
            {
                Text = "Создайте новый аккаунт",
                Font = new Font("Segoe UI", 10f),
                ForeColor = Color.FromArgb(150, 150, 180),
                AutoSize = true,
                Location = new Point(107, 65)
            };

            int y = 110;
            AddLabel("Адрес сервера", y);
            txtServerUrl = AddTb(y + 25);
            txtServerUrl.Text = ApiClient.ServerUrl;
            txtServerUrl.TextChanged += (s, e) =>
            {
                var url = txtServerUrl.Text.Trim();
                if (!string.IsNullOrEmpty(url) && !url.StartsWith("http"))
                    url = "https://" + url;
                ApiClient.ServerUrl = url;
            };
            y += 85;
            AddLabel("Имя пользователя (логин)", y);
            txtUsername = AddTb(y + 25); y += 85;
            AddLabel("Отображаемое имя", y);
            txtDisplayName = AddTb(y + 25); y += 85;
            AddLabel("Пароль", y);
            txtPassword = AddTb(y + 25);
            txtPassword.UseSystemPasswordChar = true; y += 85;
            AddLabel("Подтвердите пароль", y);
            txtConfirm = AddTb(y + 25);
            txtConfirm.UseSystemPasswordChar = true; y += 85;

            lblError = new Label
            {
                Text = "",
                ForeColor = Color.FromArgb(255, 80, 80),
                AutoSize = false,
                Size = new Size(320, 28),
                Location = new Point(30, y),
                TextAlign = ContentAlignment.MiddleLeft
            };

            var btnReg = new Button
            {
                Text = "ЗАРЕГИСТРИРОВАТЬСЯ",
                Size = new Size(320, 46),
                Location = new Point(30, y + 32),
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.FromArgb(120, 100, 255),
                ForeColor = Color.White,
                Font = new Font("Segoe UI", 11f, FontStyle.Bold),
                Cursor = Cursors.Hand
            };
            btnReg.FlatAppearance.BorderSize = 0;
            btnReg.Click += BtnReg_Click;

            var btnBack = new Button
            {
                Text = "← Уже есть аккаунт? Войти",
                Size = new Size(320, 36),
                Location = new Point(30, y + 85),
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.Transparent,
                ForeColor = Color.FromArgb(120, 100, 255),
                Font = new Font("Segoe UI", 9.5f),
                Cursor = Cursors.Hand
            };
            btnBack.FlatAppearance.BorderSize = 0;
            btnBack.Click += (s, e) => { new LoginForm().Show(); this.Close(); };

            panelMain.Controls.AddRange(new Control[] { lblTitle, lblSub, lblError, btnReg, btnBack });
            this.Controls.Add(panelMain);
        }

        private void AddLabel(string text, int y) =>
            panelMain.Controls.Add(new Label
            {
                Text = text, ForeColor = Color.FromArgb(180, 180, 210),
                AutoSize = true, Location = new Point(30, y)
            });

        private TextBox AddTb(int y)
        {
            var underline = new Panel
            {
                Size = new Size(320, 2), Location = new Point(30, y + 38),
                BackColor = Color.FromArgb(80, 80, 120)
            };
            var tb = new TextBox
            {
                Size = new Size(320, 40), Location = new Point(30, y),
                BackColor = Color.FromArgb(40, 40, 65), ForeColor = Color.White,
                BorderStyle = BorderStyle.None, Font = new Font("Segoe UI", 11f)
            };
            tb.GotFocus += (s, e) => underline.BackColor = Color.FromArgb(120, 100, 255);
            tb.LostFocus += (s, e) => underline.BackColor = Color.FromArgb(80, 80, 120);
            panelMain.Controls.AddRange(new Control[] { underline, tb });
            return tb;
        }

        private async void BtnReg_Click(object? sender, EventArgs e)
        {
            lblError.Text = "";
            if (string.IsNullOrWhiteSpace(txtUsername.Text) || string.IsNullOrWhiteSpace(txtDisplayName.Text) ||
                string.IsNullOrWhiteSpace(txtPassword.Text) || string.IsNullOrWhiteSpace(txtConfirm.Text))
            { lblError.Text = "Заполните все поля"; return; }
            if (txtUsername.Text.Trim().Length < 3) { lblError.Text = "Логин не менее 3 символов"; return; }
            if (txtPassword.Text.Length < 6) { lblError.Text = "Пароль не менее 6 символов"; return; }
            if (txtPassword.Text != txtConfirm.Text) { lblError.Text = "Пароли не совпадают"; return; }

            var resp = await ApiClient.RegisterAsync(txtUsername.Text.Trim(), txtDisplayName.Text.Trim(), txtPassword.Text);
            if (!resp.Ok) { lblError.Text = resp.Message; return; }

            MessageBox.Show("Аккаунт создан! Войдите в систему.", "Успех", MessageBoxButtons.OK, MessageBoxIcon.Information);
            new LoginForm().Show(); this.Close();
        }
    }
}

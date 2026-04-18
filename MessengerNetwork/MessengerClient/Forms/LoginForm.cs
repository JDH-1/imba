using Messenger.Services;

namespace Messenger.Forms
{
    public class LoginForm : Form
    {
        private Panel panelMain = null!;
        private TextBox txtUsername = null!;
        private TextBox txtPassword = null!;
        private TextBox txtServerUrl = null!;
        private Button btnLogin = null!;
        private Button btnRegister = null!;
        private Label lblError = null!;

        public LoginForm()
        {
            InitializeComponent();
        }

        private void InitializeComponent()
        {
            this.Text = "Messenger — Войти";
            this.Size = new Size(460, 610);
            this.StartPosition = FormStartPosition.CenterScreen;
            this.FormBorderStyle = FormBorderStyle.FixedSingle;
            this.MaximizeBox = false;
            this.BackColor = Color.FromArgb(18, 18, 30);
            this.Font = new Font("Segoe UI", 10f);

            panelMain = new Panel
            {
                Size = new Size(380, 510),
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
                Location = new Point(90, 25)
            };

            var lblSubtitle = new Label
            {
                Text = "Войдите в свой аккаунт",
                Font = new Font("Segoe UI", 10f),
                ForeColor = Color.FromArgb(150, 150, 180),
                AutoSize = true,
                Location = new Point(112, 70)
            };

            // Server URL field
            var lblServer = new Label
            {
                Text = "Адрес сервера",
                ForeColor = Color.FromArgb(120, 180, 255),
                AutoSize = true,
                Location = new Point(30, 115)
            };
            txtServerUrl = CreateTextBox(new Point(30, 140));
            txtServerUrl.Text = ApiClient.ServerUrl;
            txtServerUrl.TextChanged += (s, e) =>
            {
                var url = txtServerUrl.Text.Trim();
                if (!string.IsNullOrEmpty(url) && !url.StartsWith("http"))
                    url = "https://" + url;
                ApiClient.ServerUrl = url;
            };
            var lblUsername = new Label
            {
                Text = "Имя пользователя",
                ForeColor = Color.FromArgb(180, 180, 210),
                AutoSize = true,
                Location = new Point(30, 200)
            };
            txtUsername = CreateTextBox(new Point(30, 225));

            var lblPassword = new Label
            {
                Text = "Пароль",
                ForeColor = Color.FromArgb(180, 180, 210),
                AutoSize = true,
                Location = new Point(30, 285)
            };
            txtPassword = CreateTextBox(new Point(30, 310));
            txtPassword.UseSystemPasswordChar = true;

            lblError = new Label
            {
                Text = "",
                ForeColor = Color.FromArgb(255, 80, 80),
                AutoSize = false,
                Size = new Size(320, 30),
                Location = new Point(30, 365),
                TextAlign = ContentAlignment.MiddleLeft
            };

            btnLogin = new Button
            {
                Text = "ВОЙТИ",
                Size = new Size(320, 46),
                Location = new Point(30, 398),
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.FromArgb(120, 100, 255),
                ForeColor = Color.White,
                Font = new Font("Segoe UI", 11f, FontStyle.Bold),
                Cursor = Cursors.Hand
            };
            btnLogin.FlatAppearance.BorderSize = 0;
            btnLogin.Click += BtnLogin_Click;
            txtUsername.KeyDown += (s, e) => { if (e.KeyCode == Keys.Enter) BtnLogin_Click(null, EventArgs.Empty); };
            txtPassword.KeyDown += (s, e) => { if (e.KeyCode == Keys.Enter) BtnLogin_Click(null, EventArgs.Empty); };

            btnRegister = new Button
            {
                Text = "Нет аккаунта? Зарегистрироваться",
                Size = new Size(320, 36),
                Location = new Point(30, 455),
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.Transparent,
                ForeColor = Color.FromArgb(120, 100, 255),
                Font = new Font("Segoe UI", 9.5f),
                Cursor = Cursors.Hand
            };
            btnRegister.FlatAppearance.BorderSize = 0;
            btnRegister.Click += (s, e) => { new RegisterForm().Show(); this.Hide(); };

            panelMain.Controls.AddRange(new Control[]
            {
                lblTitle, lblSubtitle,
                lblServer, txtServerUrl,
                lblUsername, txtUsername,
                lblPassword, txtPassword,
                lblError, btnLogin, btnRegister
            });
            this.Controls.Add(panelMain);
        }

        private TextBox CreateTextBox(Point location)
        {
            var underline = new Panel
            {
                Size = new Size(320, 2),
                Location = new Point(location.X, location.Y + 38),
                BackColor = Color.FromArgb(80, 80, 120)
            };
            var tb = new TextBox
            {
                Size = new Size(320, 40),
                Location = location,
                BackColor = Color.FromArgb(40, 40, 65),
                ForeColor = Color.White,
                BorderStyle = BorderStyle.None,
                Font = new Font("Segoe UI", 11f)
            };
            tb.GotFocus += (s, e) => underline.BackColor = Color.FromArgb(120, 100, 255);
            tb.LostFocus += (s, e) => underline.BackColor = Color.FromArgb(80, 80, 120);
            panelMain.Controls.Add(underline);
            return tb;
        }

        private async void BtnLogin_Click(object? sender, EventArgs e)
        {
            lblError.Text = "";
            btnLogin.Enabled = false;
            btnLogin.Text = "Подключение...";

            var resp = await ApiClient.LoginAsync(txtUsername.Text.Trim(), txtPassword.Text);

            btnLogin.Enabled = true;
            btnLogin.Text = "ВОЙТИ";

            if (!resp.Ok) { lblError.Text = resp.Message; return; }

            Session.UserId = resp.UserId;
            Session.Token = resp.Token;
            Session.DisplayName = resp.DisplayName;
            Session.Username = resp.Username;

            await ApiClient.ConnectSignalRAsync(resp.UserId, resp.Token);

            var main = new MainForm();
            main.Show();
            this.Hide();
        }
    }
}

using Messenger.Services;

namespace Messenger.Forms
{
    public class SearchResultsForm : Form
    {
        private List<UserDto> _users;
        private FlowLayoutPanel flowPanel = null!;

        public SearchResultsForm(List<UserDto> users)
        {
            _users = users;
            InitializeComponent();
            PopulateResults();
        }

        private void InitializeComponent()
        {
            this.Text = "Поиск пользователей";
            this.Size = new Size(420, 520);
            this.StartPosition = FormStartPosition.CenterParent;
            this.FormBorderStyle = FormBorderStyle.FixedDialog;
            this.MaximizeBox = false;
            this.BackColor = Color.FromArgb(22, 22, 38);
            this.Font = new Font("Segoe UI", 10f);

            var lblTitle = new Label
            {
                Text = $"Найдено: {_users.Count}",
                Font = new Font("Segoe UI", 11f, FontStyle.Bold),
                ForeColor = Color.FromArgb(180, 180, 220),
                Dock = DockStyle.Top, Height = 40,
                Padding = new Padding(12, 10, 0, 0)
            };
            flowPanel = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown,
                WrapContents = false, AutoScroll = true,
                BackColor = Color.FromArgb(22, 22, 38), Padding = new Padding(8)
            };
            this.Controls.AddRange(new Control[] { flowPanel, lblTitle });
        }

        private void PopulateResults()
        {
            flowPanel.Controls.Clear();
            if (_users.Count == 0)
            {
                flowPanel.Controls.Add(new Label
                {
                    Text = "Никого не найдено",
                    ForeColor = Color.FromArgb(100, 100, 130),
                    AutoSize = true, Font = new Font("Segoe UI", 11f),
                    Margin = new Padding(10, 20, 0, 0)
                });
                return;
            }

            foreach (var user in _users)
                flowPanel.Controls.Add(CreateCard(user));
        }

        private Panel CreateCard(UserDto user)
        {
            var card = new Panel
            {
                Size = new Size(370, 68),
                BackColor = Color.FromArgb(30, 30, 50),
                Margin = new Padding(4)
            };

            var avatar = new Panel { Size = new Size(40, 40), Location = new Point(10, 14) };
            avatar.Paint += (s, e) =>
            {
                e.Graphics.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
                e.Graphics.FillEllipse(new SolidBrush(Color.FromArgb(100, 80, 200)), 0, 0, 39, 39);
                var ch = user.DisplayName.Length > 0 ? user.DisplayName[0].ToString().ToUpper() : "?";
                using var f = new Font("Segoe UI", 14f, FontStyle.Bold);
                var sz = e.Graphics.MeasureString(ch, f);
                e.Graphics.DrawString(ch, f, Brushes.White, (40 - sz.Width) / 2, (40 - sz.Height) / 2);
            };

            var lblName = new Label
            {
                Text = user.DisplayName,
                Font = new Font("Segoe UI", 11f, FontStyle.Bold),
                ForeColor = Color.White, AutoSize = true,
                Location = new Point(60, 12)
            };
            var lblUser = new Label
            {
                Text = $"@{user.Username}",
                Font = new Font("Segoe UI", 8.5f),
                ForeColor = Color.FromArgb(110, 110, 150), AutoSize = true,
                Location = new Point(61, 34)
            };

            var btn = new Button
            {
                Text = "+ Добавить",
                Size = new Size(105, 32), Location = new Point(248, 18),
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.FromArgb(120, 100, 255),
                ForeColor = Color.White,
                Font = new Font("Segoe UI", 9f, FontStyle.Bold),
                Cursor = Cursors.Hand
            };
            btn.FlatAppearance.BorderSize = 0;
            btn.Click += async (s, e) =>
            {
                btn.Enabled = false;
                var resp = await ApiClient.SendFriendRequestAsync(Session.UserId, Session.Token, user.Id);
                btn.Text = resp.Ok ? "Отправлено ✓" : resp.Message;
                btn.BackColor = resp.Ok ? Color.FromArgb(40, 80, 50) : Color.FromArgb(100, 40, 40);
            };

            card.Controls.AddRange(new Control[] { avatar, lblName, lblUser, btn });
            return card;
        }
    }
}

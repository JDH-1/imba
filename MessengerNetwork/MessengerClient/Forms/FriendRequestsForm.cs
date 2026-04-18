using Messenger.Services;

namespace Messenger.Forms
{
    public class FriendRequestsForm : Form
    {
        private FlowLayoutPanel flowPanel = null!;
        private Label lblTitle = null!;

        public FriendRequestsForm() { InitializeComponent(); _ = LoadAsync(); }

        private void InitializeComponent()
        {
            this.Text = "Заявки в друзья";
            this.Size = new Size(420, 500);
            this.StartPosition = FormStartPosition.CenterParent;
            this.FormBorderStyle = FormBorderStyle.FixedDialog;
            this.MaximizeBox = false;
            this.BackColor = Color.FromArgb(22, 22, 38);
            this.Font = new Font("Segoe UI", 10f);

            lblTitle = new Label
            {
                Text = "Загрузка...",
                Font = new Font("Segoe UI", 13f, FontStyle.Bold),
                ForeColor = Color.FromArgb(200, 200, 240),
                Dock = DockStyle.Top, Height = 45,
                Padding = new Padding(14, 12, 0, 0)
            };
            flowPanel = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown,
                WrapContents = false, AutoScroll = true,
                BackColor = Color.FromArgb(22, 22, 38), Padding = new Padding(8)
            };
            this.Controls.AddRange(new Control[] { flowPanel, lblTitle });
        }

        private async Task LoadAsync()
        {
            var requests = await ApiClient.GetFriendRequestsAsync(Session.UserId, Session.Token);
            flowPanel.Controls.Clear();
            lblTitle.Text = $"Входящие заявки ({requests.Count})";

            if (requests.Count == 0)
            {
                flowPanel.Controls.Add(new Label
                {
                    Text = "Нет новых заявок 👋",
                    ForeColor = Color.FromArgb(100, 100, 140),
                    AutoSize = true,
                    Font = new Font("Segoe UI", 11f),
                    Margin = new Padding(12, 20, 0, 0)
                });
                return;
            }

            foreach (var req in requests)
            {
                var card = new Panel
                {
                    Size = new Size(380, 74),
                    BackColor = Color.FromArgb(30, 30, 52),
                    Margin = new Padding(4)
                };

                var avatar = new Panel { Size = new Size(44, 44), Location = new Point(10, 15) };
                avatar.Paint += (s, e) =>
                {
                    e.Graphics.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
                    e.Graphics.FillEllipse(new SolidBrush(Color.FromArgb(100, 80, 200)), 0, 0, 43, 43);
                    var ch = req.SenderName.Length > 0 ? req.SenderName[0].ToString().ToUpper() : "?";
                    using var f = new Font("Segoe UI", 16f, FontStyle.Bold);
                    var sz = e.Graphics.MeasureString(ch, f);
                    e.Graphics.DrawString(ch, f, Brushes.White, (44 - sz.Width) / 2, (44 - sz.Height) / 2);
                };

                var lblName = new Label
                {
                    Text = req.SenderName,
                    Font = new Font("Segoe UI", 11f, FontStyle.Bold),
                    ForeColor = Color.White, AutoSize = true,
                    Location = new Point(64, 12)
                };

                var btnAccept = new Button
                {
                    Text = "✓", Size = new Size(40, 34), Location = new Point(268, 20),
                    FlatStyle = FlatStyle.Flat, BackColor = Color.FromArgb(50, 140, 80),
                    ForeColor = Color.White, Font = new Font("Segoe UI", 13f, FontStyle.Bold),
                    Cursor = Cursors.Hand
                };
                btnAccept.FlatAppearance.BorderSize = 0;

                var btnDecline = new Button
                {
                    Text = "✕", Size = new Size(40, 34), Location = new Point(316, 20),
                    FlatStyle = FlatStyle.Flat, BackColor = Color.FromArgb(140, 50, 50),
                    ForeColor = Color.White, Font = new Font("Segoe UI", 13f, FontStyle.Bold),
                    Cursor = Cursors.Hand
                };
                btnDecline.FlatAppearance.BorderSize = 0;

                var capturedReq = req;
                btnAccept.Click += async (s, e) =>
                {
                    await ApiClient.RespondFriendRequestAsync(Session.UserId, Session.Token, capturedReq.Id, true);
                    await LoadAsync();
                };
                btnDecline.Click += async (s, e) =>
                {
                    await ApiClient.RespondFriendRequestAsync(Session.UserId, Session.Token, capturedReq.Id, false);
                    await LoadAsync();
                };

                card.Controls.AddRange(new Control[] { avatar, lblName, btnAccept, btnDecline });
                flowPanel.Controls.Add(card);
            }
        }
    }
}

using Messenger.Services;

namespace Messenger.Forms
{
    public class MainForm : Form
    {
        private Panel panelSidebar = null!;
        private Label lblAppName = null!, lblUserName = null!;
        private TextBox txtSearch = null!;
        private Button btnSearch = null!, btnRequests = null!, btnLogout = null!;
        private ListBox lstFriends = null!;
        private Panel splitter = null!;

        private Panel panelChatHeader = null!;
        private Panel avatarCircle = null!;
        private Label lblChatWith = null!, lblOnlineStatus = null!;
        private RichTextBox rtbMessages = null!;
        private Panel inputPanel = null!;
        private TextBox txtMessage = null!;
        private Button btnSend = null!;
        private Label lblNoChat = null!;

        private UserDto? selectedFriend;
        private System.Windows.Forms.Timer refreshTimer = null!;
        private List<UserDto> friendsList = new();
        private bool _isLoggingOut = false;

        private int sidebarWidth = 280;
        private const int SidebarMin = 180, SidebarMax = 420;
        private bool dragging; private int dragStartX;

        public MainForm()
        {
            this.Text = $"Messenger — {Session.DisplayName}";
            this.Size = new Size(960, 660);
            this.MinimumSize = new Size(700, 480);
            this.StartPosition = FormStartPosition.CenterScreen;
            this.BackColor = Color.FromArgb(18, 18, 30);
            this.Font = new Font("Segoe UI", 10f);
            this.FormClosing += MainForm_FormClosing;
            this.Resize += (s, e) => LayoutAll();

            // Wire SignalR events
            ApiClient.OnMessageReceived += msg =>
            {
                this.Invoke(() =>
                {
                    if (selectedFriend?.Id == msg.SenderId)
                        _ = LoadMessagesAsync();
                    else
                        _ = LoadFriendsAsync(); // update unread badge
                });
            };
            ApiClient.OnFriendRequest += fromId =>
            {
                this.Invoke(() => { _ = LoadFriendsAsync(); });
            };

            BuildControls();
            LayoutAll();
            _ = LoadFriendsAsync();
            StartRefreshTimer();
        }

        private void BuildControls()
        {
            panelSidebar = new Panel { BackColor = Color.FromArgb(22, 22, 38) };

            lblAppName = new Label
            {
                Text = "💬 Messenger",
                Font = new Font("Segoe UI", 13f, FontStyle.Bold),
                ForeColor = Color.FromArgb(120, 100, 255),
                AutoSize = true, Location = new Point(15, 12)
            };
            lblUserName = new Label
            {
                Text = $"@{Session.Username}",
                Font = new Font("Segoe UI", 8.5f),
                ForeColor = Color.FromArgb(130, 130, 160),
                AutoSize = true, Location = new Point(17, 37)
            };

            txtSearch = new TextBox
            {
                PlaceholderText = "🔍  Поиск...",
                BackColor = Color.FromArgb(35, 35, 58),
                ForeColor = Color.White,
                BorderStyle = BorderStyle.None,
                Font = new Font("Segoe UI", 10f)
            };
            txtSearch.KeyDown += (s, e) => { if (e.KeyCode == Keys.Enter) BtnSearch_Click(null, EventArgs.Empty); };

            btnSearch = new Button
            {
                Text = "Найти", FlatStyle = FlatStyle.Flat,
                BackColor = Color.FromArgb(120, 100, 255), ForeColor = Color.White,
                Font = new Font("Segoe UI", 9f, FontStyle.Bold), Cursor = Cursors.Hand
            };
            btnSearch.FlatAppearance.BorderSize = 0;
            btnSearch.Click += BtnSearch_Click;

            var lblFriendsTitle = new Label
            {
                Text = "ДРУЗЬЯ",
                Font = new Font("Segoe UI", 8f, FontStyle.Bold),
                ForeColor = Color.FromArgb(100, 100, 140), AutoSize = true
            };

            lstFriends = new ListBox
            {
                BackColor = Color.FromArgb(22, 22, 38), ForeColor = Color.White,
                BorderStyle = BorderStyle.None,
                Font = new Font("Segoe UI", 11f),
                ItemHeight = 52, DrawMode = DrawMode.OwnerDrawFixed
            };
            lstFriends.DrawItem += LstFriends_DrawItem;
            lstFriends.SelectedIndexChanged += LstFriends_SelectedIndexChanged;

            btnRequests = new Button
            {
                Text = "📩  Заявки", FlatStyle = FlatStyle.Flat,
                BackColor = Color.FromArgb(40, 40, 65), ForeColor = Color.FromArgb(200, 200, 230),
                Font = new Font("Segoe UI", 9f), Cursor = Cursors.Hand, Size = new Size(120, 36)
            };
            btnRequests.FlatAppearance.BorderSize = 0;
            btnRequests.Click += (s, e) => { new FriendRequestsForm().ShowDialog(this); _ = LoadFriendsAsync(); };

            btnLogout = new Button
            {
                Text = "Выйти", FlatStyle = FlatStyle.Flat,
                BackColor = Color.FromArgb(60, 30, 30), ForeColor = Color.FromArgb(255, 120, 120),
                Font = new Font("Segoe UI", 9f), Cursor = Cursors.Hand, Size = new Size(88, 36)
            };
            btnLogout.FlatAppearance.BorderSize = 0;
            btnLogout.Click += BtnLogout_Click;

            panelSidebar.Controls.AddRange(new Control[] { lblAppName, lblUserName, txtSearch, btnSearch, lblFriendsTitle, lstFriends, btnRequests, btnLogout });

            splitter = new Panel { Width = 5, BackColor = Color.FromArgb(40, 40, 65), Cursor = Cursors.VSplit };
            splitter.MouseDown += (s, e) => { if (e.Button == MouseButtons.Left) { dragging = true; dragStartX = e.X; } };
            splitter.MouseMove += (s, e) =>
            {
                if (!dragging) return;
                int w = Math.Clamp(sidebarWidth + (e.X - dragStartX + splitter.Left - sidebarWidth), SidebarMin, SidebarMax);
                if (w == sidebarWidth) return;
                sidebarWidth = w; LayoutAll();
            };
            splitter.MouseUp += (s, e) => dragging = false;

            panelChatHeader = new Panel { BackColor = Color.FromArgb(25, 25, 42), Visible = false };
            panelChatHeader.Paint += (s, e) =>
            {
                using var pen = new Pen(Color.FromArgb(40, 40, 65), 1);
                e.Graphics.DrawLine(pen, 0, panelChatHeader.Height - 1, panelChatHeader.Width, panelChatHeader.Height - 1);
            };

            avatarCircle = new Panel { Size = new Size(40, 40), Location = new Point(12, 11) };
            avatarCircle.Paint += (s, e) =>
            {
                e.Graphics.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
                e.Graphics.FillEllipse(new SolidBrush(Color.FromArgb(120, 100, 255)), 0, 0, 39, 39);
                if (selectedFriend != null)
                {
                    var ch = (selectedFriend?.DisplayName?.Length ?? 0) > 0 ? selectedFriend!.DisplayName[0].ToString().ToUpper() : "?";
                    using var f = new Font("Segoe UI", 15f, FontStyle.Bold);
                    var sz = e.Graphics.MeasureString(ch, f);
                    e.Graphics.DrawString(ch, f, Brushes.White, (40 - sz.Width) / 2, (40 - sz.Height) / 2);
                }
            };

            lblChatWith = new Label { Font = new Font("Segoe UI", 13f, FontStyle.Bold), ForeColor = Color.White, AutoSize = true, Location = new Point(60, 10) };
            lblOnlineStatus = new Label { Font = new Font("Segoe UI", 9f), AutoSize = true, Location = new Point(62, 35) };
            panelChatHeader.Controls.AddRange(new Control[] { avatarCircle, lblChatWith, lblOnlineStatus });

            lblNoChat = new Label
            {
                Text = "💬\r\nВыберите диалог\r\nили найдите нового друга",
                Font = new Font("Segoe UI", 14f),
                ForeColor = Color.FromArgb(70, 70, 100),
                TextAlign = ContentAlignment.MiddleCenter, Visible = true
            };

            rtbMessages = new RichTextBox
            {
                BackColor = Color.FromArgb(18, 18, 30), ForeColor = Color.White,
                BorderStyle = BorderStyle.None, ReadOnly = true,
                Font = new Font("Segoe UI", 10.5f),
                ScrollBars = RichTextBoxScrollBars.Vertical, Visible = false
            };

            inputPanel = new Panel { BackColor = Color.FromArgb(25, 25, 42), Visible = false };
            txtMessage = new TextBox
            {
                BackColor = Color.FromArgb(35, 35, 58), ForeColor = Color.White,
                BorderStyle = BorderStyle.None, Font = new Font("Segoe UI", 11f),
                PlaceholderText = "Написать сообщение..."
            };
            txtMessage.KeyDown += (s, e) =>
            {
                if (e.KeyCode == Keys.Enter && !e.Shift)
                {
                    e.SuppressKeyPress = true;
                    BtnSend_Click(null, EventArgs.Empty);
                }
            };
            btnSend = new Button
            {
                Text = "➤", FlatStyle = FlatStyle.Flat,
                BackColor = Color.FromArgb(120, 100, 255), ForeColor = Color.White,
                Font = new Font("Segoe UI", 14f), Cursor = Cursors.Hand, Size = new Size(50, 40)
            };
            btnSend.FlatAppearance.BorderSize = 0;
            btnSend.Click += BtnSend_Click;
            inputPanel.Controls.AddRange(new Control[] { txtMessage, btnSend });

            this.Controls.AddRange(new Control[] { panelChatHeader, lblNoChat, rtbMessages, inputPanel, splitter, panelSidebar });
        }

        private void LayoutAll()
        {
            int W = this.ClientSize.Width, H = this.ClientSize.Height;
            int sw = sidebarWidth, sp = 5, cx = sw + sp, cw = W - cx;
            int headerH = 62, inputH = 65, bottomH = 55, topBarH = 60, searchH = 50, titleH = 28;

            panelSidebar.Bounds = new Rectangle(0, 0, sw, H);
            txtSearch.Bounds = new Rectangle(10, topBarH + 8, sw - 78, 34);
            btnSearch.Bounds = new Rectangle(sw - 65, topBarH + 8, 58, 34);

            int titleY = topBarH + searchH;
            foreach (Control c in panelSidebar.Controls)
                if (c is Label l && l.Text == "ДРУЗЬЯ") l.Location = new Point(12, titleY + 4);

            lstFriends.Bounds = new Rectangle(0, titleY + titleH, sw, H - titleY - titleH - bottomH);
            btnRequests.Bounds = new Rectangle(12, H - bottomH + 10, 120, 36);
            btnLogout.Bounds = new Rectangle(sw - 100, H - bottomH + 10, 88, 36);

            splitter.Bounds = new Rectangle(sw, 0, sp, H);
            panelChatHeader.Bounds = new Rectangle(cx, 0, cw, headerH);
            lblNoChat.Bounds = new Rectangle(cx, 0, cw, H);
            rtbMessages.Bounds = new Rectangle(cx, headerH, cw, H - headerH - inputH);
            inputPanel.Bounds = new Rectangle(cx, H - inputH, cw, inputH);

            int iw = inputPanel.Width;
            if (iw > 80) { txtMessage.Bounds = new Rectangle(12, 12, iw - 74, 40); btnSend.Bounds = new Rectangle(iw - 62, 12, 50, 40); }
        }

        private void LstFriends_DrawItem(object? sender, DrawItemEventArgs e)
        {
            if (e.Index < 0 || e.Index >= friendsList.Count) return;
            var friend = friendsList[e.Index];
            var g = e.Graphics;
            bool sel = (e.State & DrawItemState.Selected) == DrawItemState.Selected;
            g.FillRectangle(new SolidBrush(sel ? Color.FromArgb(45, 42, 80) : Color.FromArgb(22, 22, 38)), e.Bounds);
            var ar = new Rectangle(e.Bounds.X + 8, e.Bounds.Y + 8, 36, 36);
            g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
            g.FillEllipse(new SolidBrush(Color.FromArgb(100, 80, 200)), ar);
            var ini = friend.DisplayName.Length > 0 ? friend.DisplayName[0].ToString().ToUpper() : "?";
            using var iF = new Font("Segoe UI", 13f, FontStyle.Bold);
            var iSz = g.MeasureString(ini, iF);
            g.DrawString(ini, iF, Brushes.White, ar.X + (ar.Width - iSz.Width) / 2, ar.Y + (ar.Height - iSz.Height) / 2);
            if (friend.IsOnline) g.FillEllipse(Brushes.LimeGreen, e.Bounds.X + 36, e.Bounds.Y + 38, 10, 10);
            using var nF = new Font("Segoe UI", 11f, FontStyle.Bold);
            g.DrawString(friend.DisplayName, nF, Brushes.White, e.Bounds.X + 55, e.Bounds.Y + 8);
            using var sF = new Font("Segoe UI", 8.5f);
            g.DrawString($"@{friend.Username}", sF, new SolidBrush(Color.FromArgb(120, 120, 155)), e.Bounds.X + 55, e.Bounds.Y + 30);
            g.DrawLine(new Pen(Color.FromArgb(35, 35, 55)), e.Bounds.Left, e.Bounds.Bottom - 1, e.Bounds.Right, e.Bounds.Bottom - 1);
        }

        private void LstFriends_SelectedIndexChanged(object? sender, EventArgs e)
        {
            if (lstFriends.SelectedIndex < 0 || lstFriends.SelectedIndex >= friendsList.Count) return;
            selectedFriend = friendsList[lstFriends.SelectedIndex];
            lblNoChat.Visible = false;
            rtbMessages.Visible = true;
            panelChatHeader.Visible = true;
            inputPanel.Visible = true;
            lblChatWith.Text = selectedFriend.DisplayName;
            lblOnlineStatus.Text = selectedFriend.IsOnline ? "● В сети" : "● Не в сети";
            lblOnlineStatus.ForeColor = selectedFriend.IsOnline ? Color.FromArgb(80, 220, 80) : Color.FromArgb(120, 120, 150);
            panelChatHeader.Invalidate(true);
            LayoutAll();
            _ = LoadMessagesAsync();
            txtMessage.Focus();
        }

        private async Task LoadMessagesAsync()
        {
            if (selectedFriend == null) return;
            var messages = await ApiClient.GetMessagesAsync(Session.UserId, selectedFriend.Id, Session.Token);
            rtbMessages.Clear();

            string? lastDate = null;
            foreach (var msg in messages)
            {
                var dateStr = msg.SentAt.ToLocalTime().ToString("dd MMMM yyyy");
                if (dateStr != lastDate)
                {
                    AppendCentered($"── {dateStr} ──", Color.FromArgb(80, 80, 110));
                    lastDate = dateStr;
                }
                bool isMe = msg.SenderId == Session.UserId;
                AppendColored(isMe ? "Вы  " : msg.SenderName + "  ", isMe ? Color.FromArgb(150, 130, 255) : Color.FromArgb(80, 180, 255), true);
                AppendColored(msg.SentAt.ToLocalTime().ToString("HH:mm") + "\n", Color.FromArgb(80, 80, 110), false);
                AppendColored(msg.Content + "\n\n", isMe ? Color.FromArgb(230, 228, 255) : Color.White, false);
            }
            rtbMessages.SelectionStart = rtbMessages.Text.Length;
            rtbMessages.ScrollToCaret();
            lstFriends.Invalidate();
        }

        private void AppendColored(string text, Color color, bool bold)
        {
            rtbMessages.SelectionStart = rtbMessages.Text.Length;
            rtbMessages.SelectionColor = color;
            rtbMessages.SelectionFont = new Font("Segoe UI", 10.5f, bold ? FontStyle.Bold : FontStyle.Regular);
            rtbMessages.AppendText(text);
        }
        private void AppendCentered(string text, Color color)
        {
            rtbMessages.SelectionStart = rtbMessages.Text.Length;
            rtbMessages.SelectionAlignment = HorizontalAlignment.Center;
            rtbMessages.SelectionColor = color;
            rtbMessages.SelectionFont = new Font("Segoe UI", 8.5f);
            rtbMessages.AppendText(text + "\n");
            rtbMessages.SelectionAlignment = HorizontalAlignment.Left;
        }

        private async void BtnSend_Click(object? sender, EventArgs e)
        {
            if (selectedFriend == null || string.IsNullOrWhiteSpace(txtMessage.Text)) return;
            var text = txtMessage.Text.Trim();
            txtMessage.Clear();
            await ApiClient.SendMessageAsync(Session.UserId, Session.Token, selectedFriend.Id, text);
            await LoadMessagesAsync();
        }

        private async void BtnSearch_Click(object? sender, EventArgs e)
        {
            var q = txtSearch.Text.Trim();
            if (string.IsNullOrEmpty(q)) { await LoadFriendsAsync(); return; }
            var results = await ApiClient.SearchUsersAsync(q, Session.UserId);
            new SearchResultsForm(results).ShowDialog(this);
            await LoadFriendsAsync();
        }

        private async Task LoadFriendsAsync()
        {
            friendsList = await ApiClient.GetFriendsAsync(Session.UserId, Session.Token);
            int selectedId = selectedFriend?.Id ?? -1;
            lstFriends.Items.Clear();
            foreach (var f in friendsList) lstFriends.Items.Add(f.DisplayName);

            // Restore selection after refresh
            if (selectedId >= 0)
            {
                int idx = friendsList.FindIndex(f => f.Id == selectedId);
                if (idx >= 0) lstFriends.SelectedIndex = idx;
            }

            var reqs = await ApiClient.GetFriendRequestsAsync(Session.UserId, Session.Token);
            btnRequests.Text = reqs.Count > 0 ? $"📩  Заявки ({reqs.Count})" : "📩  Заявки";
        }

        private void StartRefreshTimer()
        {
            refreshTimer = new System.Windows.Forms.Timer { Interval = 5000 };
            refreshTimer.Tick += async (s, e) =>
            {
                await LoadFriendsAsync();
                if (selectedFriend != null) await LoadMessagesAsync();
            };
            refreshTimer.Start();
        }

        private void MainForm_FormClosing(object? sender, FormClosingEventArgs e)
        {
            if (_isLoggingOut) return;
            refreshTimer?.Stop();
            _ = ApiClient.LogoutAsync(Session.UserId, Session.Token);
            _ = ApiClient.DisconnectAsync();
        }

        private async void BtnLogout_Click(object? sender, EventArgs e)
        {
            _isLoggingOut = true;
            refreshTimer?.Stop();
            await ApiClient.LogoutAsync(Session.UserId, Session.Token);
            await ApiClient.DisconnectAsync();
            Session.Clear();
            var login = new LoginForm();
            this.Close();
            login.Show();
        }
    }
}

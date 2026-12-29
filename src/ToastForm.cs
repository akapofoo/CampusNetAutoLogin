using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace CampusNet
{
    internal class ToastForm : Form
    {
        private static ToastForm _current;
        private readonly Timer _closeTimer;
        private readonly string _title;

        public static ToastForm ShowToast(string title, string message, bool success)
        {
            if (_current != null && !_current.IsDisposed)
            {
                try
                {
                    _current.Close();
                }
                catch
                {
                }
            }

            ToastForm toast = new ToastForm(title, message, success);
            _current = toast;
            toast.FormClosed += delegate
            {
                if (_current == toast)
                {
                    _current = null;
                }
            };
            toast.Show();
            return toast;
        }

        private ToastForm(string title, string message, bool success)
        {
            _title = title;
            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            TopMost = true;
            StartPosition = FormStartPosition.Manual;
            AutoScaleMode = AutoScaleMode.Dpi;
            AutoScaleDimensions = new SizeF(96F, 96F);
            ClientSize = new Size(380, 100);
            BackColor = Color.FromArgb(15, 23, 42);
            DoubleBuffered = true;

            Color accent = success
                ? Color.FromArgb(16, 185, 129)
                : Color.FromArgb(239, 68, 68);

            Panel bar = new Panel
            {
                Location = new Point(0, 0),
                Size = new Size(6, ClientSize.Height),
                BackColor = accent
            };

            Label icon = new Label
            {
                Text = success ? "✓" : "!",
                Font = new Font("Segoe UI Symbol", 17F, FontStyle.Bold),
                ForeColor = accent,
                BackColor = Color.Transparent,
                TextAlign = ContentAlignment.MiddleCenter,
                Location = new Point(18, 18),
                Size = new Size(28, 34)
            };

            Label titleLabel = new Label
            {
                Text = title,
                Font = new Font("Microsoft YaHei UI", 11F, FontStyle.Bold),
                ForeColor = Color.White,
                BackColor = Color.Transparent,
                AutoSize = false,
                Location = new Point(52, 13),
                Size = new Size(286, 28)
            };

            Label messageLabel = new Label
            {
                Text = message,
                Font = new Font("Microsoft YaHei UI", 9F),
                ForeColor = Color.FromArgb(203, 213, 225),
                BackColor = Color.Transparent,
                AutoSize = false,
                AutoEllipsis = true,
                Location = new Point(52, 41),
                Size = new Size(306, 44)
            };

            Label closeLabel = new Label
            {
                Text = "×",
                Font = new Font("Microsoft YaHei UI", 12F),
                ForeColor = Color.FromArgb(148, 163, 184),
                BackColor = Color.Transparent,
                TextAlign = ContentAlignment.MiddleCenter,
                Location = new Point(348, 6),
                Size = new Size(24, 24),
                Cursor = Cursors.Hand
            };
            closeLabel.Click += delegate { Close(); };
            closeLabel.MouseEnter += delegate { closeLabel.ForeColor = Color.White; };
            closeLabel.MouseLeave += delegate
            {
                closeLabel.ForeColor = Color.FromArgb(148, 163, 184);
            };

            EventHandler closeOnClick = delegate { Close(); };
            Click += closeOnClick;
            bar.Click += closeOnClick;
            icon.Click += closeOnClick;
            titleLabel.Click += closeOnClick;
            messageLabel.Click += closeOnClick;

            Controls.Add(bar);
            Controls.Add(icon);
            Controls.Add(titleLabel);
            Controls.Add(messageLabel);
            Controls.Add(closeLabel);

            _closeTimer = new Timer();
            _closeTimer.Interval = 6000;
            _closeTimer.Tick += delegate
            {
                _closeTimer.Stop();
                Close();
            };
        }

        protected override bool ShowWithoutActivation
        {
            get { return true; }
        }

        protected override CreateParams CreateParams
        {
            get
            {
                CreateParams parameters = base.CreateParams;
                parameters.ExStyle |= 0x08000000; // WS_EX_NOACTIVATE
                parameters.ExStyle |= 0x00000080; // WS_EX_TOOLWINDOW
                return parameters;
            }
        }

        protected override void OnLoad(EventArgs e)
        {
            base.OnLoad(e);
            UpdateRegion();
            PositionToast();
        }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            _closeTimer.Start();
            Logger.Info("通知已显示：" + _title + "，位置 " + Bounds);
        }

        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            _closeTimer.Stop();
            _closeTimer.Dispose();
            base.OnFormClosed(e);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            using (GraphicsPath path = RoundedButton.CreateRoundRect(
                new Rectangle(0, 0, Width - 1, Height - 1), 12))
            using (Pen pen = new Pen(Color.FromArgb(30, 41, 59)))
            {
                e.Graphics.DrawPath(pen, path);
            }
        }

        private void UpdateRegion()
        {
            using (GraphicsPath path = RoundedButton.CreateRoundRect(
                new Rectangle(0, 0, Width - 1, Height - 1), 12))
            {
                Region old = Region;
                Region = new Region(path);
                if (old != null)
                {
                    old.Dispose();
                }
            }
        }

        private void PositionToast()
        {
            Rectangle area = Screen.PrimaryScreen.WorkingArea;
            Location = new Point(
                area.Right - Width - 16,
                area.Bottom - Height - 16);
        }
    }
}

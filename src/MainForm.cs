using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Threading;
using System.Windows.Forms;

namespace CampusNet
{
    internal class MainForm : Form
    {
        private static readonly Color BackgroundColor = Color.FromArgb(243, 246, 251);
        private static readonly Color TextColor = Color.FromArgb(15, 23, 42);
        private static readonly Color MutedColor = Color.FromArgb(100, 116, 139);
        private static readonly Color BlueColor = Color.FromArgb(37, 99, 235);
        private static readonly Color GreenColor = Color.FromArgb(16, 185, 129);
        private static readonly Color AmberColor = Color.FromArgb(245, 158, 11);
        private static readonly Color RedColor = Color.FromArgb(239, 68, 68);

        private readonly AppConfig _config;
        private readonly bool _startedFromAutostart;
        private readonly object _operationLock = new object();
        private readonly ManualResetEvent _wake = new ManualResetEvent(false);
        private readonly Queue<string> _logLines = new Queue<string>();

        private volatile PortalClient _portal;
        private Thread _worker;
        private volatile bool _stopping;
        private bool _reallyExit;
        private bool _trayHintShown;
        private bool _syncingAutoStart;
        private bool _initializing = true;
        private readonly DateTime _startedAt = DateTime.Now;
        private DateTime _lastToastAt = DateTime.MinValue;
        private int _lastToastKind;
        private string _lastFailureToast = "";
        private LoginState? _lastLoggedState;

        private Label _lblDot;
        private Label _lblStatus;
        private Label _lblDetail;
        private Label _lblAccount;
        private RoundedButton _btnLogin;
        private RoundedButton _btnCheck;
        private CheckBox _chkAuto;
        private CheckBox _chkMin;
        private TextBox _txtLog;
        private NotifyIcon _tray;
        private ToolStripMenuItem _trayAutoItem;

        public MainForm(AppConfig config, bool startedFromAutostart)
        {
            _config = config;
            _startedFromAutostart = startedFromAutostart;
            _portal = new PortalClient(config.Portal);

            Text = Program.AppTitle;
            ClientSize = new Size(480, 640);
            StartPosition = FormStartPosition.CenterScreen;
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            BackColor = BackgroundColor;
            Font = new Font("Microsoft YaHei UI", 9F);
            DoubleBuffered = true;

            try
            {
                Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
            }
            catch
            {
            }
            if (Icon == null)
            {
                Icon = SystemIcons.Application;
            }

            BuildInterface();
            BuildTrayIcon();

            Logger.LineWritten += OnLogLine;
            Logger.Info("程序已启动" + (_startedFromAutostart ? "（开机自启动）" : ""));
            Logger.Info("登录页：" + _config.Portal + "，运营商：" + _config.OperatorDisplay);
            _lblAccount.Text = AppConfig.MaskAccount(_config.Account) + "  ·  " + _config.OperatorDisplay;

            // Encrypt a first-run plaintext password, and keep the executable path in the
            // startup entry correct if the program folder was moved.
            _config.Save();
            if (_config.AutoStart
                && _config.HasCredentials
                && !AutoStartHelper.IsConfigured(Application.ExecutablePath))
            {
                TryApplyAutoStart(true, false);
            }
            _chkAuto.Checked = _config.AutoStart;
            _chkMin.Checked = _config.StartMinimized;
            _initializing = false;
        }

        private void BuildInterface()
        {
            Panel header = new Panel
            {
                Location = new Point(0, 0),
                Size = new Size(480, 96),
                BackColor = Color.FromArgb(11, 18, 32)
            };
            header.Paint += delegate(object sender, PaintEventArgs e)
            {
                using (LinearGradientBrush brush = new LinearGradientBrush(
                    header.ClientRectangle,
                    Color.FromArgb(11, 18, 32),
                    Color.FromArgb(30, 58, 138),
                    18f))
                {
                    e.Graphics.FillRectangle(brush, header.ClientRectangle);
                }
                using (Pen pen = new Pen(Color.FromArgb(59, 130, 246), 1f))
                {
                    e.Graphics.DrawLine(pen, 0, header.Height - 1, header.Width, header.Height - 1);
                }
            };

            Label title = new Label
            {
                Text = "校园网自动登录",
                Font = new Font("Microsoft YaHei UI", 19F, FontStyle.Bold),
                ForeColor = Color.White,
                BackColor = Color.Transparent,
                AutoSize = true,
                Location = new Point(24, 14)
            };
            Label subtitle = new Label
            {
                Text = "Dr.COM · " + _config.OperatorDisplay + " · 掉线自动重连",
                Font = new Font("Microsoft YaHei UI", 9F),
                ForeColor = Color.FromArgb(169, 184, 212),
                BackColor = Color.Transparent,
                AutoSize = true,
                Location = new Point(26, 56)
            };
            header.Controls.Add(title);
            header.Controls.Add(subtitle);

            RoundedPanel statusCard = new RoundedPanel
            {
                Location = new Point(24, 112),
                Size = new Size(432, 104),
                CornerRadius = 12,
                FillColor = Color.White,
                BorderColor = Color.FromArgb(229, 234, 243)
            };

            _lblDot = new Label
            {
                Text = "●",
                Font = new Font("Microsoft YaHei UI", 18F),
                ForeColor = Color.FromArgb(148, 163, 184),
                BackColor = Color.Transparent,
                TextAlign = ContentAlignment.MiddleCenter,
                Location = new Point(12, 18),
                Size = new Size(30, 30)
            };
            _lblStatus = new Label
            {
                Text = "正在检查网络…",
                Font = new Font("Microsoft YaHei UI", 15F, FontStyle.Bold),
                ForeColor = TextColor,
                BackColor = Color.Transparent,
                AutoSize = false,
                Location = new Point(48, 14),
                Size = new Size(368, 30),
                TextAlign = ContentAlignment.MiddleLeft
            };
            _lblDetail = new Label
            {
                Text = "正在检测当前网络连接",
                Font = new Font("Microsoft YaHei UI", 9F),
                ForeColor = MutedColor,
                BackColor = Color.Transparent,
                AutoSize = false,
                Location = new Point(50, 48),
                Size = new Size(364, 44)
            };
            statusCard.Controls.Add(_lblDot);
            statusCard.Controls.Add(_lblStatus);
            statusCard.Controls.Add(_lblDetail);

            Label accountCaption = new Label
            {
                Text = "账号",
                Font = new Font("Microsoft YaHei UI", 9F),
                ForeColor = MutedColor,
                BackColor = Color.Transparent,
                AutoSize = true,
                Location = new Point(24, 237)
            };
            _lblAccount = new Label
            {
                Text = AppConfig.MaskAccount(_config.Account),
                Font = new Font("Microsoft YaHei UI", 9.5F, FontStyle.Bold),
                ForeColor = TextColor,
                BackColor = Color.Transparent,
                AutoSize = false,
                Location = new Point(64, 233),
                Size = new Size(320, 24)
            };
            LinkLabel settingsLink = new LinkLabel
            {
                Text = "设置",
                Font = new Font("Microsoft YaHei UI", 9F),
                LinkColor = BlueColor,
                ActiveLinkColor = Color.FromArgb(29, 78, 216),
                VisitedLinkColor = BlueColor,
                BackColor = Color.Transparent,
                AutoSize = true,
                Location = new Point(400, 235)
            };
            settingsLink.LinkClicked += delegate { OpenSettings(); };

            _btnLogin = new RoundedButton
            {
                Text = "立即登录",
                Location = new Point(24, 264),
                Size = new Size(268, 44),
                Font = new Font("Microsoft YaHei UI", 10.5F, FontStyle.Bold),
                CornerRadius = 10
            };
            _btnLogin.Click += delegate { ManualLogin(); };

            _btnCheck = new RoundedButton
            {
                Text = "检测网络",
                Location = new Point(304, 264),
                Size = new Size(152, 44),
                Font = new Font("Microsoft YaHei UI", 9.5F),
                NormalColor = Color.White,
                HoverColor = Color.FromArgb(239, 246, 255),
                PressedColor = Color.FromArgb(219, 234, 254),
                ForeColor = BlueColor,
                BorderColor = Color.FromArgb(191, 219, 254),
                CornerRadius = 10
            };
            _btnCheck.Click += delegate { CheckNetwork(); };

            _chkAuto = new CheckBox
            {
                Text = "开机自动登录（推荐）",
                Font = new Font("Microsoft YaHei UI", 9F),
                ForeColor = Color.FromArgb(51, 65, 85),
                BackColor = Color.Transparent,
                AutoSize = true,
                Location = new Point(24, 326)
            };
            _chkAuto.CheckedChanged += delegate { OnAutoStartChanged(); };

            _chkMin = new CheckBox
            {
                Text = "启动时最小化到托盘",
                Font = new Font("Microsoft YaHei UI", 9F),
                ForeColor = Color.FromArgb(51, 65, 85),
                BackColor = Color.Transparent,
                AutoSize = true,
                Location = new Point(238, 326)
            };
            _chkMin.CheckedChanged += delegate
            {
                if (_initializing)
                {
                    return;
                }
                _config.StartMinimized = _chkMin.Checked;
                _config.Save();
            };

            Label logTitle = new Label
            {
                Text = "运行日志",
                Font = new Font("Microsoft YaHei UI", 9F, FontStyle.Bold),
                ForeColor = Color.FromArgb(51, 65, 85),
                BackColor = Color.Transparent,
                AutoSize = true,
                Location = new Point(24, 362)
            };
            LinkLabel clearLink = new LinkLabel
            {
                Text = "清空",
                Font = new Font("Microsoft YaHei UI", 9F),
                LinkColor = MutedColor,
                ActiveLinkColor = TextColor,
                VisitedLinkColor = MutedColor,
                BackColor = Color.Transparent,
                AutoSize = true,
                Location = new Point(416, 362)
            };
            clearLink.LinkClicked += delegate
            {
                _logLines.Clear();
                _txtLog.Clear();
            };

            _txtLog = new TextBox
            {
                Location = new Point(24, 386),
                Size = new Size(432, 204),
                Multiline = true,
                ReadOnly = true,
                ScrollBars = ScrollBars.Vertical,
                BackColor = Color.FromArgb(11, 18, 32),
                ForeColor = Color.FromArgb(199, 210, 229),
                Font = new Font("Consolas", 8.5F),
                BorderStyle = BorderStyle.FixedSingle,
                WordWrap = true,
                TabStop = false
            };

            Label footer = new Label
            {
                Text = "关闭窗口后会在托盘继续运行",
                Font = new Font("Microsoft YaHei UI", 8.5F),
                ForeColor = Color.FromArgb(148, 163, 184),
                BackColor = Color.Transparent,
                AutoSize = true,
                Location = new Point(24, 608)
            };
            LinkLabel exitLink = new LinkLabel
            {
                Text = "退出",
                Font = new Font("Microsoft YaHei UI", 8.5F),
                LinkColor = Color.FromArgb(100, 116, 139),
                ActiveLinkColor = TextColor,
                VisitedLinkColor = Color.FromArgb(100, 116, 139),
                BackColor = Color.Transparent,
                AutoSize = true,
                Location = new Point(424, 608)
            };
            exitLink.LinkClicked += delegate { ExitApplication(); };

            Controls.Add(header);
            Controls.Add(statusCard);
            Controls.Add(accountCaption);
            Controls.Add(_lblAccount);
            Controls.Add(settingsLink);
            Controls.Add(_btnLogin);
            Controls.Add(_btnCheck);
            Controls.Add(_chkAuto);
            Controls.Add(_chkMin);
            Controls.Add(logTitle);
            Controls.Add(clearLink);
            Controls.Add(_txtLog);
            Controls.Add(footer);
            Controls.Add(exitLink);
        }

        private void BuildTrayIcon()
        {
            ContextMenuStrip menu = new ContextMenuStrip();
            menu.Font = new Font("Microsoft YaHei UI", 9F);

            ToolStripMenuItem openItem = new ToolStripMenuItem("打开主界面");
            openItem.Click += delegate { ShowFromTray(); };

            ToolStripMenuItem loginItem = new ToolStripMenuItem("立即登录");
            loginItem.Click += delegate
            {
                ShowFromTray();
                ManualLogin();
            };

            _trayAutoItem = new ToolStripMenuItem("开机自动登录");
            _trayAutoItem.CheckOnClick = true;
            _trayAutoItem.Checked = _config.AutoStart;
            _trayAutoItem.CheckedChanged += delegate
            {
                if (_syncingAutoStart)
                {
                    return;
                }
                _syncingAutoStart = true;
                _chkAuto.Checked = _trayAutoItem.Checked;
                _syncingAutoStart = false;
                ApplyAutoStart(_trayAutoItem.Checked);
            };

            ToolStripMenuItem exitItem = new ToolStripMenuItem("退出");
            exitItem.Click += delegate { ExitApplication(); };

            menu.Items.Add(openItem);
            menu.Items.Add(loginItem);
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add(_trayAutoItem);
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add(exitItem);

            _tray = new NotifyIcon
            {
                Icon = Icon,
                Text = "校园网自动登录",
                Visible = true,
                ContextMenuStrip = menu
            };
            _tray.DoubleClick += delegate { ShowFromTray(); };
        }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            BeginInvoke(new Action(AfterShown));
        }

        private void AfterShown()
        {
            if (_stopping || IsDisposed)
            {
                return;
            }

            if (!_config.HasCredentials)
            {
                Logger.Info("首次使用，等待填写账号密码");
                SetStatus("请先设置账号", "填写你自己的校园网账号和密码", AmberColor);
                using (SettingsForm form = new SettingsForm(_config, true))
                {
                    if (form.ShowDialog(this) == DialogResult.OK)
                    {
                        ApplySettings();
                    }
                }
            }

            if (_startedFromAutostart && _config.StartMinimized && _config.HasCredentials)
            {
                HideToTray(false);
            }

            StartWorker();
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            if (WindowState == FormWindowState.Minimized)
            {
                HideToTray(false);
            }
        }

        protected override void WndProc(ref Message m)
        {
            if (m.Msg == Program.WM_SHOWME)
            {
                ShowFromTray();
                return;
            }
            base.WndProc(ref m);
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            if (!_reallyExit && e.CloseReason == CloseReason.UserClosing)
            {
                e.Cancel = true;
                HideToTray(true);
                return;
            }

            _stopping = true;
            _wake.Set();
            if (_worker != null && _worker.IsAlive)
            {
                _worker.Join(2000);
            }
            if (_tray != null)
            {
                _tray.Visible = false;
                _tray.Dispose();
                _tray = null;
            }
            Logger.LineWritten -= OnLogLine;
            base.OnFormClosing(e);
        }

        private void StartWorker()
        {
            _worker = new Thread(WorkerLoop);
            _worker.IsBackground = true;
            _worker.Name = "CampusNetWorker";
            _worker.Start();
        }

        private void WorkerLoop()
        {
            int failures = 0;
            while (!_stopping)
            {
                if (!_config.HasCredentials)
                {
                    SetStatus("请先设置账号", "点击“设置”填写自己的校园网账号和密码", AmberColor);
                    _wake.WaitOne(60000);
                    _wake.Reset();
                    continue;
                }

                LoginOutcome outcome = null;
                try
                {
                    SetStatus("正在检查网络…", "正在检测当前网络连接", BlueColor);
                    lock (_operationLock)
                    {
                        outcome = _portal.CheckAndLogin(_config);
                    }
                    ApplyOutcome(outcome);
                    if (outcome.IsSuccess)
                    {
                        failures = 0;
                    }
                    else
                    {
                        failures++;
                    }
                }
                catch (Exception ex)
                {
                    Logger.Error("运行异常：" + ex.Message);
                    SetStatus("程序异常", ex.Message, RedColor);
                    failures++;
                }

                int wait = ComputeWait(outcome, failures);
                _wake.WaitOne(wait);
                _wake.Reset();
            }
        }

        private int ComputeWait(LoginOutcome outcome, int failures)
        {
            if (outcome == null)
            {
                return 15000;
            }
            switch (outcome.State)
            {
                case LoginState.Online:
                    return 60000;
                case LoginState.Success:
                    return 15000;
                case LoginState.AlreadyOnline:
                    return 60000;
                case LoginState.AuthFailed:
                    return 300000;
                case LoginState.ConfigError:
                    return 60000;
                case LoginState.PortalUnreachable:
                    return 20000;
                case LoginState.NotLoggedIn:
                    return 30000;
                default:
                    return Math.Min(120000, 10000 * (1 << Math.Min(failures, 3)));
            }
        }

        private void ApplyOutcome(LoginOutcome outcome)
        {
            if (outcome == null || _stopping)
            {
                return;
            }
            if (InvokeRequired)
            {
                try
                {
                    BeginInvoke(new Action<LoginOutcome>(ApplyOutcome), outcome);
                }
                catch
                {
                }
                return;
            }

            string detail = outcome.Message;
            if (!string.IsNullOrEmpty(outcome.Ip))
            {
                detail = "IP " + outcome.Ip + " · " + detail;
            }
            LogStateChange(outcome);
            NotifyResult(outcome);

            switch (outcome.State)
            {
                case LoginState.Online:
                    SetStatus("已连接", BuildOnlineDetail(detail), GreenColor);
                    break;
                case LoginState.Success:
                    SetStatus("登录成功", BuildOnlineDetail(detail), GreenColor);
                    break;
                case LoginState.AlreadyOnline:
                    SetStatus("已在线", BuildOnlineDetail(detail), GreenColor);
                    break;
                case LoginState.NotLoggedIn:
                    SetStatus("尚未登录", detail + "，点击“立即登录”", AmberColor);
                    break;
                case LoginState.AuthFailed:
                    SetStatus("登录失败", detail + "，稍后会自动重试", RedColor);
                    break;
                case LoginState.PortalUnreachable:
                    SetStatus("等待校园网…", "请先连接校园网 Wi-Fi，程序会自动重试", AmberColor);
                    break;
                case LoginState.ConfigError:
                    SetStatus("配置有误", detail, RedColor);
                    break;
                default:
                    SetStatus("网络未就绪", detail + "，稍后重试", AmberColor);
                    break;
            }
        }

        private void LogStateChange(LoginOutcome outcome)
        {
            if (_lastLoggedState == outcome.State)
            {
                return;
            }
            _lastLoggedState = outcome.State;
            if (outcome.State == LoginState.Online)
            {
                Logger.Info("网络正常，无需登录");
            }
            else if (outcome.IsSuccess)
            {
                Logger.Info("登录成功" + (string.IsNullOrEmpty(outcome.Ip) ? "" : "，IP=" + outcome.Ip));
            }
            else if (outcome.State == LoginState.PortalUnreachable)
            {
                Logger.Warn("未检测到校园网登录页，等待网络恢复");
            }
            else
            {
                Logger.Warn("自动登录未完成：" + outcome.Message);
            }
        }

        private string BuildOnlineDetail(string fallback)
        {
            string detail = fallback;
            if (!string.IsNullOrEmpty(_config.LastLogin))
            {
                detail += " · 上次登录 " + _config.LastLogin.Substring(11);
            }
            return detail;
        }

        private void SetStatus(string title, string detail, Color color)
        {
            if (IsDisposed)
            {
                return;
            }
            if (InvokeRequired)
            {
                try
                {
                    BeginInvoke(new Action<string, string, Color>(SetStatus), title, detail, color);
                }
                catch
                {
                }
                return;
            }

            _lblStatus.Text = title;
            _lblDetail.Text = detail;
            _lblDot.ForeColor = color;
            if (_tray != null)
            {
                _tray.Text = Truncate("校园网自动登录 · " + title, 63);
            }
        }

        private void ManualLogin()
        {
            if (_stopping)
            {
                return;
            }
            if (!_config.HasCredentials)
            {
                OpenSettings();
                return;
            }
            SetStatus("正在登录…", "正在检测网络并尝试登录", BlueColor);
            Logger.Info("手动触发登录");
            _wake.Set();
        }

        private void CheckNetwork()
        {
            if (_stopping)
            {
                return;
            }
            SetStatus("正在检测…", "检查当前网络连接", BlueColor);
            ThreadPool.QueueUserWorkItem(delegate
            {
                try
                {
                    LoginOutcome outcome;
                    lock (_operationLock)
                    {
                        outcome = _portal.CheckOnly();
                    }
                    ApplyOutcome(outcome);
                }
                catch (Exception ex)
                {
                    Logger.Warn("检测网络失败：" + ex.Message);
                    SetStatus("检测失败", ex.Message, RedColor);
                }
            });
        }

        private void OpenSettings()
        {
            bool firstRun = !_config.HasCredentials;
            using (SettingsForm form = new SettingsForm(_config, firstRun))
            {
                if (form.ShowDialog(this) != DialogResult.OK)
                {
                    return;
                }
            }
            ApplySettings();
        }

        private void ApplySettings()
        {
            _config.Save();
            _portal = new PortalClient(_config.Portal);
            _lblAccount.Text = AppConfig.MaskAccount(_config.Account)
                + "  ·  " + _config.OperatorDisplay;
            Logger.Info("设置已更新");
            if (_config.AutoStart
                && _config.HasCredentials
                && !AutoStartHelper.IsConfigured(Application.ExecutablePath))
            {
                TryApplyAutoStart(true, false);
            }
            SetStatus("设置已保存", "正在登录…", BlueColor);
            _wake.Set();
        }

        private void OnAutoStartChanged()
        {
            if (_initializing || _syncingAutoStart)
            {
                return;
            }
            _syncingAutoStart = true;
            if (_trayAutoItem != null)
            {
                _trayAutoItem.Checked = _chkAuto.Checked;
            }
            _syncingAutoStart = false;
            ApplyAutoStart(_chkAuto.Checked);
        }

        private void ApplyAutoStart(bool enabled)
        {
            _config.AutoStart = enabled;
            _config.Save();
            TryApplyAutoStart(enabled, true);
        }

        private void TryApplyAutoStart(bool enabled, bool notify)
        {
            try
            {
                if (enabled && !_config.HasCredentials)
                {
                    Logger.Info("尚未设置账号，暂不开启开机启动");
                    if (notify)
                    {
                        SetStatus("请先设置账号", "填好账号密码后再开启开机自动登录", AmberColor);
                    }
                    return;
                }

                if (enabled && AutoStartHelper.IsConfigured(Application.ExecutablePath))
                {
                    Logger.Info("开机自动登录已启用");
                    if (notify)
                    {
                        SetStatus("已开启开机自动登录", "下次登录 Windows 后会自动连接校园网", GreenColor);
                    }
                    return;
                }

                AutoStartHelper.Set(enabled, Application.ExecutablePath);
                Logger.Info(enabled ? "已开启开机自动登录" : "已关闭开机自动登录");
                if (notify)
                {
                    SetStatus(
                        enabled ? "已开启开机自动登录" : "已关闭开机自动登录",
                        enabled ? "下次登录 Windows 后会自动连接校园网" : "需要手动打开本程序",
                        enabled ? GreenColor : MutedColor);
                }
            }
            catch (Exception ex)
            {
                Logger.FileError("开机启动设置失败：" + ex.Message);
                if (notify)
                {
                    SetStatus("开机启动设置失败", "可能被安全软件拦截，请稍后重试", RedColor);
                    MessageBox.Show(
                        this,
                        "设置开机启动失败：\n" + ex.Message,
                        Program.AppTitle,
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Warning);
                }
            }
        }

        private void HideToTray(bool userAction)
        {
            Hide();
            ShowInTaskbar = false;
            if (userAction && !_trayHintShown && _tray != null)
            {
                _tray.ShowBalloonTip(
                    3500,
                    "校园网自动登录",
                    "程序仍在后台运行，双击托盘图标可重新打开。",
                    ToolTipIcon.Info);
                _trayHintShown = true;
            }
        }

        private void ShowFromTray()
        {
            if (IsDisposed)
            {
                return;
            }
            ShowInTaskbar = true;
            Show();
            WindowState = FormWindowState.Normal;
            Activate();
            BringToFront();
        }

        private void NotifyResult(LoginOutcome outcome)
        {
            if (outcome == null || _stopping || outcome.State == LoginState.ConfigError)
            {
                return;
            }

            bool success = outcome.IsSuccess;
            if (!success && outcome.State == LoginState.NotLoggedIn)
            {
                return;
            }

            DateTime now = DateTime.Now;

            // At boot the Wi-Fi may still be connecting. Do not call a transient
            // failure a result until the program has waited a little while.
            if (!success && _lastToastKind == 0
                && (outcome.State == LoginState.PortalUnreachable
                    || outcome.State == LoginState.NetworkError)
                && (now - _startedAt).TotalSeconds < 90)
            {
                return;
            }

            if (success && _lastToastKind == 1)
            {
                return;
            }

            if (!success && _lastToastKind == 2
                && string.Equals(outcome.Message, _lastFailureToast, StringComparison.Ordinal)
                && (now - _lastToastAt).TotalMinutes < 10)
            {
                return;
            }

            if (_lastToastAt != DateTime.MinValue
                && (now - _lastToastAt).TotalSeconds < 15)
            {
                return;
            }

            _lastToastAt = now;
            _lastToastKind = success ? 1 : 2;

            try
            {
                if (success)
                {
                    string detail = string.IsNullOrEmpty(outcome.Ip)
                        ? "网络连接正常"
                        : "IP " + outcome.Ip;
                    if (outcome.State == LoginState.Online)
                    {
                        ToastForm.ShowToast(
                            "校园网已连接",
                            "网络正常，可以正常上网 · " + detail,
                            true);
                    }
                    else
                    {
                        ToastForm.ShowToast(
                            "校园网登录成功",
                            "已自动登录 · " + detail,
                            true);
                    }
                }
                else
                {
                    _lastFailureToast = outcome.Message;
                    ToastForm.ShowToast(
                        "校园网自动登录失败",
                        Truncate(outcome.Message, 90),
                        false);
                }
            }
            catch (Exception ex)
            {
                Logger.FileError("显示通知失败：" + ex.Message);
            }
        }

        private void ExitApplication()
        {
            _reallyExit = true;
            Close();
        }

        private void OnLogLine(string line)
        {
            if (IsDisposed)
            {
                return;
            }
            try
            {
                if (InvokeRequired)
                {
                    BeginInvoke(new Action<string>(OnLogLine), line);
                    return;
                }

                _logLines.Enqueue(line);
                while (_logLines.Count > 200)
                {
                    _logLines.Dequeue();
                }
                _txtLog.Text = string.Join("\r\n", _logLines.ToArray());
                _txtLog.SelectionStart = _txtLog.TextLength;
                _txtLog.ScrollToCaret();
            }
            catch
            {
            }
        }

        private static string Truncate(string value, int max)
        {
            if (string.IsNullOrEmpty(value) || value.Length <= max)
            {
                return value;
            }
            return value.Substring(0, max - 1) + "…";
        }
    }
}

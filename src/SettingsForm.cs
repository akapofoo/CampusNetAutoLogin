using System;
using System.Drawing;
using System.Windows.Forms;

namespace CampusNet
{
    internal class SettingsForm : Form
    {
        private readonly AppConfig _config;
        private readonly TextBox _txtAccount;
        private readonly TextBox _txtPassword;
        private readonly TextBox _txtPortal;
        private readonly ComboBox _cboOperator;
        private readonly CheckBox _chkShowPassword;

        public SettingsForm(AppConfig config, bool firstRun)
        {
            _config = config;
            Text = firstRun ? "首次使用 - 填写账号密码" : "登录设置";
            ClientSize = new Size(420, 424);
            StartPosition = FormStartPosition.CenterParent;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            ShowInTaskbar = false;
            BackColor = Color.FromArgb(243, 246, 251);
            Font = new Font("Microsoft YaHei UI", 9F);

            Label title = new Label
            {
                Text = firstRun ? "首次使用" : "登录设置",
                Font = new Font("Microsoft YaHei UI", 14F, FontStyle.Bold),
                ForeColor = Color.FromArgb(15, 23, 42),
                BackColor = Color.Transparent,
                AutoSize = true,
                Location = new Point(24, 18)
            };
            Label subtitle = new Label
            {
                Text = firstRun
                    ? "请填写你自己的校园网账号密码，IP 会自动识别"
                    : "账号信息只保存在本机，不会上传到其他服务器",
                Font = new Font("Microsoft YaHei UI", 8.5F),
                ForeColor = Color.FromArgb(100, 116, 139),
                BackColor = Color.Transparent,
                AutoSize = true,
                Location = new Point(26, 50)
            };

            _txtAccount = MakeTextBox(24, 102, 372);
            _txtPassword = MakeTextBox(24, 166, 300);
            _txtPassword.UseSystemPasswordChar = true;
            _txtPortal = MakeTextBox(24, 294, 372);

            _cboOperator = new ComboBox
            {
                Location = new Point(24, 230),
                Size = new Size(372, 28),
                DropDownStyle = ComboBoxStyle.DropDownList,
                Font = new Font("Microsoft YaHei UI", 9.5F)
            };
            _cboOperator.Items.Add("校园网");
            _cboOperator.Items.Add("中国移动");
            _cboOperator.Items.Add("中国电信");

            _chkShowPassword = new CheckBox
            {
                Text = "显示密码",
                Font = new Font("Microsoft YaHei UI", 8.5F),
                ForeColor = Color.FromArgb(100, 116, 139),
                BackColor = Color.Transparent,
                AutoSize = true,
                Location = new Point(332, 170)
            };
            _chkShowPassword.CheckedChanged += delegate
            {
                _txtPassword.UseSystemPasswordChar = !_chkShowPassword.Checked;
            };

            RoundedButton save = new RoundedButton
            {
                Text = "保存",
                Location = new Point(306, 352),
                Size = new Size(90, 38),
                Font = new Font("Microsoft YaHei UI", 9.5F, FontStyle.Bold),
                CornerRadius = 8
            };
            save.Click += delegate { SaveAndClose(); };

            RoundedButton cancel = new RoundedButton
            {
                Text = "取消",
                Location = new Point(204, 352),
                Size = new Size(90, 38),
                Font = new Font("Microsoft YaHei UI", 9.5F),
                NormalColor = Color.White,
                HoverColor = Color.FromArgb(241, 245, 249),
                PressedColor = Color.FromArgb(226, 232, 240),
                ForeColor = Color.FromArgb(71, 85, 105),
                BorderColor = Color.FromArgb(203, 213, 225),
                CornerRadius = 8
            };
            cancel.Click += delegate
            {
                DialogResult = DialogResult.Cancel;
                Close();
            };

            Label accountLabel = MakeLabel("账号", 24, 78);
            Label passwordLabel = MakeLabel("密码", 24, 142);
            Label operatorLabel = MakeLabel(
                firstRun ? "运营商（选你平时登录时的那项）" : "运营商",
                24, 206);
            Label portalLabel = MakeLabel("登录页地址", 24, 270);
            Label portalHint = new Label
            {
                Text = "一般无需修改，例如 10.10.20.2",
                Font = new Font("Microsoft YaHei UI", 8F),
                ForeColor = Color.FromArgb(148, 163, 184),
                BackColor = Color.Transparent,
                AutoSize = true,
                Location = new Point(26, 324)
            };
            Label securityNote = new Label
            {
                Text = "密码使用 Windows 当前用户凭据加密保存",
                Font = new Font("Microsoft YaHei UI", 8F),
                ForeColor = Color.FromArgb(148, 163, 184),
                BackColor = Color.Transparent,
                AutoSize = true,
                Location = new Point(24, 398)
            };

            Controls.Add(title);
            Controls.Add(subtitle);
            Controls.Add(accountLabel);
            Controls.Add(_txtAccount);
            Controls.Add(passwordLabel);
            Controls.Add(_txtPassword);
            Controls.Add(_chkShowPassword);
            Controls.Add(operatorLabel);
            Controls.Add(_cboOperator);
            Controls.Add(portalLabel);
            Controls.Add(_txtPortal);
            Controls.Add(portalHint);
            Controls.Add(securityNote);
            Controls.Add(save);
            Controls.Add(cancel);

            AcceptButton = save;
            CancelButton = cancel;

            Load += delegate { LoadValues(); };
        }

        private static Label MakeLabel(string text, int x, int y)
        {
            return new Label
            {
                Text = text,
                Font = new Font("Microsoft YaHei UI", 9F),
                ForeColor = Color.FromArgb(71, 85, 105),
                BackColor = Color.Transparent,
                AutoSize = true,
                Location = new Point(x, y)
            };
        }

        private static TextBox MakeTextBox(int x, int y, int width)
        {
            return new TextBox
            {
                Location = new Point(x, y),
                Size = new Size(width, 28),
                Font = new Font("Microsoft YaHei UI", 9.5F),
                BorderStyle = BorderStyle.FixedSingle
            };
        }

        private void LoadValues()
        {
            _txtAccount.Text = _config.Account;
            _txtPassword.Text = _config.Password;
            _txtPortal.Text = _config.Portal;
            _cboOperator.SelectedIndex = Math.Max(0, Math.Min(2, _config.Operator));
            _txtAccount.Focus();
            _txtAccount.SelectAll();
        }

        private void SaveAndClose()
        {
            string account = _txtAccount.Text.Trim();
            string password = _txtPassword.Text;
            string portal = AppConfig.NormalizePortal(_txtPortal.Text.Trim());

            if (account.Length == 0)
            {
                MessageBox.Show(this, "请输入账号。", Text,
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                _txtAccount.Focus();
                return;
            }
            if (password.Length == 0)
            {
                MessageBox.Show(this, "请输入密码。", Text,
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                _txtPassword.Focus();
                return;
            }
            if (portal.Length == 0)
            {
                MessageBox.Show(this, "请输入登录页地址。", Text,
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                _txtPortal.Focus();
                return;
            }

            _config.Account = account;
            _config.Password = password;
            _config.Portal = portal;
            _config.Operator = _cboOperator.SelectedIndex;
            DialogResult = DialogResult.OK;
            Close();
        }
    }
}

using System;
using System.Drawing;
using System.Windows.Forms;
using LibreHardwareMonitor.Hardware;

namespace TuringScreenTest
{
    public partial class MainForm : Form
    {
        private LcdCommRevA? lcdComm;
        private System.Windows.Forms.Timer? clockTimer;
        private System.Windows.Forms.Timer? marqueeTimer;
        private System.Windows.Forms.Timer? bitcoinTimer;
        private System.Windows.Forms.Timer? timeFrameSwitchTimer;
        private int marqueeX = 0;
        private bool isMarqueeRunning = false;
        private BitcoinMonitor bitcoinMonitor = new BitcoinMonitor();
        private int currentTimeFrameIndex = 0;
        private readonly BitcoinMonitor.TimeFrame[] timeFrames = new[]
        {
            BitcoinMonitor.TimeFrame.ThirtyMinutes,  // 30分足
            BitcoinMonitor.TimeFrame.OneHour,        // 1時間足
            BitcoinMonitor.TimeFrame.FourHours,      // 4時間足
            BitcoinMonitor.TimeFrame.OneDay,         // 日足
            BitcoinMonitor.TimeFrame.OneWeek         // 週足
        };

        public MainForm()
        {
            InitializeComponent();
            
            // 設定を読み込む
            LoadSettings();
            
            LoadComPorts();
            
            // 注：Native Messaging Hostは別プロセスとして起動される
            // （Chrome拡張機能が --native-messaging-host 引数付きで起動）
            // GUIモードでは起動しない
            
            // 起動時に自動接続を試みる
            this.Load += MainForm_Load;
        }

        private async void MainForm_Load(object? sender, EventArgs e)
        {
            // UIが表示されてから少し待つ
            await Task.Delay(500);
            
            // 設定で自動接続が有効な場合のみ
            if (settings.AutoConnectOnStartup)
            {
                // 自動接続を試みる
                TryAutoConnect();
            }
        }

        // 設定を読み込んでUIに反映
        private void LoadSettings()
        {
            try
            {
                settings = AppSettings.Load();
                
                // UIに設定を反映（InitializeComponent後に実行されるため、Loadイベントで反映）
                this.Shown += (s, e) =>
                {
                    trackBrightness.Value = settings.Brightness;
                    cmbOrientation.SelectedIndex = settings.Orientation;
                    txtLogoPath.Text = settings.LogoImagePath;
                };
            }
            catch
            {
                // エラー時はデフォルト設定
                settings = new AppSettings();
            }
        }

        // 設定を保存
        private void SaveSettings()
        {
            try
            {
                if (lcdComm != null && cmbComPort.SelectedItem != null)
                {
                    settings.LastComPort = cmbComPort.SelectedItem.ToString() ?? "";
                }
                settings.Brightness = trackBrightness.Value;
                settings.Orientation = cmbOrientation.SelectedIndex;
                settings.LogoImagePath = txtLogoPath.Text;
                settings.Save();
            }
            catch
            {
                // エラーは無視
            }
        }

        private void InitializeComponent()
        {
            this.Text = "Turing Smart Screen テストツール";
            this.Size = new Size(620, 960);
            this.FormBorderStyle = FormBorderStyle.FixedDialog;
            this.MaximizeBox = false;
            this.StartPosition = FormStartPosition.CenterScreen;
            this.AutoScroll = true;

            // グループボックス: 接続
            var grpConnection = new GroupBox
            {
                Text = "📡 接続",
                Location = new Point(10, 10),
                Size = new Size(580, 110),
                Font = new Font(this.Font.FontFamily, 9, FontStyle.Bold)
            };
            this.Controls.Add(grpConnection);

            // COMポート選択
            var lblComPort = new Label
            {
                Text = "COMポート:",
                Location = new Point(10, 25),
                AutoSize = true
            };
            grpConnection.Controls.Add(lblComPort);

            cmbComPort = new ComboBox
            {
                Location = new Point(100, 22),
                Size = new Size(150, 25),
                DropDownStyle = ComboBoxStyle.DropDownList
            };
            grpConnection.Controls.Add(cmbComPort);

            btnRefresh = new Button
            {
                Text = "更新",
                Location = new Point(260, 21),
                Size = new Size(80, 25)
            };
            btnRefresh.Click += BtnRefresh_Click;
            grpConnection.Controls.Add(btnRefresh);

            btnAutoDetect = new Button
            {
                Text = "自動検出",
                Location = new Point(350, 21),
                Size = new Size(90, 25)
            };
            btnAutoDetect.Click += BtnAutoDetect_Click;
            grpConnection.Controls.Add(btnAutoDetect);

            // 接続ボタン
            btnConnect = new Button
            {
                Text = "接続",
                Location = new Point(10, 60),
                Size = new Size(100, 30)
            };
            btnConnect.Click += BtnConnect_Click;
            grpConnection.Controls.Add(btnConnect);

            btnDisconnect = new Button
            {
                Text = "切断",
                Location = new Point(120, 60),
                Size = new Size(100, 30),
                Enabled = false
            };
            btnDisconnect.Click += BtnDisconnect_Click;
            grpConnection.Controls.Add(btnDisconnect);

            lblStatus = new Label
            {
                Text = "未接続",
                Location = new Point(230, 67),
                Size = new Size(300, 20),
                ForeColor = Color.Red
            };
            grpConnection.Controls.Add(lblStatus);

            // グループボックス: 画面設定（旧：画面制御）
            var grpControl = new GroupBox
            {
                Text = "⚙️ 画面設定",
                Location = new Point(10, 130),
                Size = new Size(580, 100),
                Font = new Font(this.Font.FontFamily, 9, FontStyle.Bold)
            };
            this.Controls.Add(grpControl);

            // クリアボタン
            btnClear = new Button
            {
                Text = "画面クリア",
                Location = new Point(10, 25),
                Size = new Size(120, 30),
                Enabled = false
            };
            btnClear.Click += BtnClear_Click;
            grpControl.Controls.Add(btnClear);

            // 🆘 リセットボタン（緊急用）
            btnReset = new Button
            {
                Text = "🆘 画面リセット",
                Location = new Point(10, 60),
                Size = new Size(120, 30),
                Enabled = false,
                BackColor = Color.OrangeRed,
                ForeColor = Color.White,
                Font = new Font(this.Font.FontFamily, 9, FontStyle.Bold)
            };
            btnReset.Click += BtnReset_Click;
            grpControl.Controls.Add(btnReset);

            // 輝度設定
            var lblBrightness = new Label
            {
                Text = "輝度:",
                Location = new Point(150, 27),
                AutoSize = true
            };
            grpControl.Controls.Add(lblBrightness);

            trackBrightness = new TrackBar
            {
                Location = new Point(200, 20),
                Size = new Size(250, 45),
                Minimum = 0,
                Maximum = 100,
                Value = 25,
                TickFrequency = 10,
                Enabled = false
            };
            trackBrightness.ValueChanged += TrackBrightness_ValueChanged;
            grpControl.Controls.Add(trackBrightness);

            lblBrightnessValue = new Label
            {
                Text = "25%",
                Location = new Point(460, 27),
                Size = new Size(50, 20)
            };
            grpControl.Controls.Add(lblBrightnessValue);

            // 向き設定
            var lblOrientation = new Label
            {
                Text = "向き:",
                Location = new Point(150, 67),
                AutoSize = true
            };
            grpControl.Controls.Add(lblOrientation);

            cmbOrientation = new ComboBox
            {
                Location = new Point(190, 64),
                Size = new Size(120, 25),
                DropDownStyle = ComboBoxStyle.DropDownList,
                Enabled = false
            };
            cmbOrientation.Items.AddRange(new object[] { "縦", "横", "縦(反転)", "横(反転)" });
            cmbOrientation.SelectedIndex = 1; // デフォルトは横向き
            cmbOrientation.SelectedIndexChanged += CmbOrientation_SelectedIndexChanged;
            grpControl.Controls.Add(cmbOrientation);

            // リセット説明ラベル
            var lblResetInfo = new Label
            {
                Text = "※ 画面が乱れた時は「🆘 画面リセット」を使用",
                Location = new Point(320, 67),
                Size = new Size(250, 20),
                ForeColor = Color.DarkRed,
                Font = new Font(this.Font.FontFamily, 8)
            };
            grpControl.Controls.Add(lblResetInfo);

            // グループボックス: 起動時ロゴ設定を追加（画面設定の下に配置）
            var grpLogo = new GroupBox
            {
                Text = "🖼️ 起動時ロゴ設定",
                Location = new Point(10, 240),
                Size = new Size(580, 80),
                Font = new Font(this.Font.FontFamily, 9, FontStyle.Bold)
            };
            this.Controls.Add(grpLogo);

            var lblLogoPath = new Label
            {
                Text = "ロゴ画像:",
                Location = new Point(10, 27),
                AutoSize = true
            };
            grpLogo.Controls.Add(lblLogoPath);

            txtLogoPath = new TextBox
            {
                Location = new Point(80, 24),
                Size = new Size(350, 25),
                ReadOnly = true,
                Text = settings.LogoImagePath
            };
            grpLogo.Controls.Add(txtLogoPath);

            btnSelectLogo = new Button
            {
                Text = "画像を選択",
                Location = new Point(440, 23),
                Size = new Size(120, 27)
            };
            btnSelectLogo.Click += BtnSelectLogo_Click;
            grpLogo.Controls.Add(btnSelectLogo);

            var lblLogoInfo = new Label
            {
                Text = "※ 接続時に2秒間表示されます（未設定の場合は表示なし）",
                Location = new Point(10, 55),
                Size = new Size(400, 20),
                ForeColor = Color.Gray,
                Font = new Font(this.Font.FontFamily, 8)
            };
            grpLogo.Controls.Add(lblLogoInfo);

            // グループボックス: テキスト表示
            var grpText = new GroupBox
            {
                Text = "📝 テキスト表示",
                Location = new Point(10, 330),
                Size = new Size(580, 200),
                Font = new Font(this.Font.FontFamily, 9, FontStyle.Bold)
            };
            this.Controls.Add(grpText);

            // テキスト入力
            var lblText = new Label
            {
                Text = "表示テキスト:",
                Location = new Point(10, 25),
                AutoSize = true
            };
            grpText.Controls.Add(lblText);

            txtDisplayText = new TextBox
            {
                Text = "Hello Turing Screen!",
                Location = new Point(10, 50),
                Size = new Size(540, 25)
            };
            grpText.Controls.Add(txtDisplayText);

            // 座標設定
            var lblX = new Label
            {
                Text = "X座標:",
                Location = new Point(10, 85),
                AutoSize = true
            };
            grpText.Controls.Add(lblX);

            numX = new NumericUpDown
            {
                Location = new Point(60, 82),
                Size = new Size(80, 25),
                Maximum = 800,
                Value = 10
            };
            grpText.Controls.Add(numX);

            var lblY = new Label
            {
                Text = "Y座標:",
                Location = new Point(160, 85),
                AutoSize = true
            };
            grpText.Controls.Add(lblY);

            numY = new NumericUpDown
            {
                Location = new Point(210, 82),
                Size = new Size(80, 25),
                Maximum = 1024,
                Value = 10
            };
            grpText.Controls.Add(numY);

            // フォントサイズ
            var lblFontSize = new Label
            {
                Text = "フォントサイズ:",
                Location = new Point(10, 120),
                AutoSize = true
            };
            grpText.Controls.Add(lblFontSize);

            numFontSize = new NumericUpDown
            {
                Location = new Point(110, 117),
                Size = new Size(80, 25),
                Minimum = 8,
                Maximum = 100,
                Value = 24
            };
            grpText.Controls.Add(numFontSize);

            // 文字色
            var lblFontColor = new Label
            {
                Text = "文字色:",
                Location = new Point(210, 120),
                AutoSize = true
            };
            grpText.Controls.Add(lblFontColor);

            btnFontColor = new Button
            {
                Location = new Point(270, 117),
                Size = new Size(80, 25),
                BackColor = Color.White
            };
            btnFontColor.Click += BtnFontColor_Click;
            grpText.Controls.Add(btnFontColor);

            // 背景色
            var lblBgColor = new Label
            {
                Text = "背景色:",
                Location = new Point(370, 120),
                AutoSize = true
            };
            grpText.Controls.Add(lblBgColor);

            btnBgColor = new Button
            {
                Location = new Point(430, 117),
                Size = new Size(80, 25),
                BackColor = Color.Black
            };
            btnBgColor.Click += BtnBgColor_Click;
            grpText.Controls.Add(btnBgColor);

            // 表示ボタン
            btnDisplayText = new Button
            {
                Text = "テキストを表示",
                Location = new Point(10, 160),
                Size = new Size(150, 30),
                Enabled = false
            };
            btnDisplayText.Click += BtnDisplayText_Click;
            grpText.Controls.Add(btnDisplayText);

            // グループボックス: システムモニター
            var grpSystemMonitor = new GroupBox
            {
                Text = "📊 システムモニター（リアルタイム表示）",
                Location = new Point(10, 540),
                Size = new Size(580, 100),
                Font = new Font(this.Font.FontFamily, 9, FontStyle.Bold)
            };
            this.Controls.Add(grpSystemMonitor);

            // システムモニター開始
            btnStartClock = new Button
            {
                Text = "モニター開始",
                Location = new Point(10, 25),
                Size = new Size(130, 30),
                Enabled = false
            };
            btnStartClock.Click += BtnStartClock_Click;
            grpSystemMonitor.Controls.Add(btnStartClock);

            btnStopClock = new Button
            {
                Text = "停止",
                Location = new Point(150, 25),
                Size = new Size(80, 30),
                Enabled = false
            };
            btnStopClock.Click += BtnStopClock_Click;
            grpSystemMonitor.Controls.Add(btnStopClock);

            lblClockStatus = new Label
            {
                Text = "時刻・CPU・温度・メモリを高速表示（10fps）",
                Location = new Point(240, 32),
                Size = new Size(330, 20),
                ForeColor = Color.Gray
            };
            grpSystemMonitor.Controls.Add(lblClockStatus);

            // 更新統計
            lblUpdateStats = new Label
            {
                Text = "更新回数: 0 / 平均速度: -",
                Location = new Point(10, 65),
                Size = new Size(400, 20)
            };
            grpSystemMonitor.Controls.Add(lblUpdateStats);

            // グループボックス: マーキー機能
            var grpMarquee = new GroupBox
            {
                Text = "📜 マーキー（文字を流す）",
                Location = new Point(10, 650),
                Size = new Size(580, 120),
                Font = new Font(this.Font.FontFamily, 9, FontStyle.Bold)
            };
            this.Controls.Add(grpMarquee);

            // マーキーテキスト
            var lblMarqueeText = new Label
            {
                Text = "流すテキスト:",
                Location = new Point(10, 30),
                AutoSize = true,
                Font = new Font(this.Font.FontFamily, 8.25f)
            };
            grpMarquee.Controls.Add(lblMarqueeText);

            txtMarqueeText = new TextBox
            {
                Text = "★ Turing Smart Screen ★ リアルタイム表示テスト ★",
                Location = new Point(10, 50),
                Size = new Size(560, 25)
            };
            grpMarquee.Controls.Add(txtMarqueeText);

            // マーキー速度
            var lblMarqueeSpeed = new Label
            {
                Text = "速度:",
                Location = new Point(10, 90),
                AutoSize = true,
                Font = new Font(this.Font.FontFamily, 8.25f)
            };
            grpMarquee.Controls.Add(lblMarqueeSpeed);

            numMarqueeSpeed = new NumericUpDown
            {
                Location = new Point(60, 87),
                Size = new Size(80, 25),
                Minimum = 10,
                Maximum = 500,
                Value = 50,
                Increment = 10
            };
            grpMarquee.Controls.Add(numMarqueeSpeed);

            var lblMarqueeSpeedMs = new Label
            {
                Text = "ms (小さいほど速い)",
                Location = new Point(150, 90),
                AutoSize = true,
                Font = new Font(this.Font.FontFamily, 8.25f)
            };
            grpMarquee.Controls.Add(lblMarqueeSpeedMs);

            // マーキー開始/停止
            btnStartMarquee = new Button
            {
                Text = "マーキー開始",
                Location = new Point(300, 85),
                Size = new Size(130, 30),
                Enabled = false
            };
            btnStartMarquee.Click += BtnStartMarquee_Click;
            grpMarquee.Controls.Add(btnStartMarquee);

            btnStopMarquee = new Button
            {
                Text = "マーキー停止",
                Location = new Point(440, 85),
                Size = new Size(130, 30),
                Enabled = false
            };
            btnStopMarquee.Click += BtnStopMarquee_Click;
            grpMarquee.Controls.Add(btnStopMarquee);

            // グループボックス: ビットコインモニター
            var grpBitcoin = new GroupBox
            {
                Text = "₿ ビットコイン価格モニター",
                Location = new Point(10, 780),
                Size = new Size(580, 140),
                Font = new Font(this.Font.FontFamily, 9, FontStyle.Bold),
                ForeColor = Color.DarkGoldenrod
            };
            this.Controls.Add(grpBitcoin);

            // ビットコインモニター開始
            btnStartBitcoin = new Button
            {
                Text = "₿ 価格監視開始",
                Location = new Point(10, 25),
                Size = new Size(130, 30),
                Enabled = false
            };
            btnStartBitcoin.Click += BtnStartBitcoin_Click;
            grpBitcoin.Controls.Add(btnStartBitcoin);

            btnStopBitcoin = new Button
            {
                Text = "停止",
                Location = new Point(150, 25),
                Size = new Size(80, 30),
                Enabled = false
            };
            btnStopBitcoin.Click += BtnStopBitcoin_Click;
            grpBitcoin.Controls.Add(btnStopBitcoin);

            // 更新間隔情報
            var lblBitcoinInterval = new Label
            {
                Text = "価格更新: 60秒ごと（API制限対応）",
                Location = new Point(240, 32),
                AutoSize = true,
                Font = new Font(this.Font.FontFamily, 8.25f),
                ForeColor = Color.Gray
            };
            grpBitcoin.Controls.Add(lblBitcoinInterval);

            // ビットコイン状態
            lblBitcoinStatus = new Label
            {
                Text = "停止中",
                Location = new Point(10, 65),
                Size = new Size(560, 20),
                ForeColor = Color.Gray
            };
            grpBitcoin.Controls.Add(lblBitcoinStatus);

            // グラフ表示オプション
            chkShowChart = new CheckBox
            {
                Text = "価格チャートを表示",
                Location = new Point(10, 90),
                AutoSize = true,
                Checked = true
            };
            grpBitcoin.Controls.Add(chkShowChart);

            chkShowPrice = new CheckBox
            {
                Text = "価格テキストを表示",
                Location = new Point(180, 90),
                AutoSize = true,
                Checked = true
            };
            grpBitcoin.Controls.Add(chkShowPrice);

            // API情報
            var lblBitcoinApi = new Label
            {
                Text = "API: CoinGecko（無料・認証不要）",
                Location = new Point(10, 115),
                AutoSize = true,
                Font = new Font(this.Font.FontFamily, 7.5f),
                ForeColor = Color.Gray
            };
            grpBitcoin.Controls.Add(lblBitcoinApi);
        }

        private ComboBox cmbComPort = null!;
        private Button btnRefresh = null!;
        private Button btnAutoDetect = null!;
        private Button btnConnect = null!;
        private Button btnDisconnect = null!;
        private Label lblStatus = null!;
        private TextBox txtLogoPath = null!;
        private Button btnSelectLogo = null!;
        private TextBox txtDisplayText = null!;
        private NumericUpDown numX = null!;
        private NumericUpDown numY = null!;
        private NumericUpDown numFontSize = null!;
        private Button btnFontColor = null!;
        private Button btnBgColor = null!;
        private Button btnDisplayText = null!;
        private Button btnClear = null!;
        private Button btnReset = null!;
        private TrackBar trackBrightness = null!;
        private Label lblBrightnessValue = null!;
        private ComboBox cmbOrientation = null!;
        private Button btnStartClock = null!;
        private Button btnStopClock = null!;
        private Label lblClockStatus = null!;
        private Label lblUpdateStats = null!;
        private TextBox txtMarqueeText = null!;
        private NumericUpDown numMarqueeSpeed = null!;
        private Button btnStartMarquee = null!;
        private Button btnStopMarquee = null!;
        private Button btnStartBitcoin = null!;
        private Button btnStopBitcoin = null!;
        private Label lblBitcoinStatus = null!;
        private CheckBox chkShowChart = null!;
        private CheckBox chkShowPrice = null!;

        private int updateCount = 0;
        private DateTime? updateStartTime = null;
        private List<double> updateTimes = new List<double>();
        private AppSettings settings = new AppSettings();
        private System.Diagnostics.PerformanceCounter? cpuCounter;
        private Computer? computer;

        private void LoadComPorts()
        {
            cmbComPort.Items.Clear();
            var ports = LcdCommRevA.GetAvailableComPorts();
            if (ports.Length > 0)
            {
                cmbComPort.Items.AddRange(ports);
                cmbComPort.SelectedIndex = 0;
            }
        }

        // 🚀 自動接続を試みる
        private void TryAutoConnect()
        {
            try
            {
                lblStatus.Text = "デバイスを自動検出中...";
                lblStatus.ForeColor = Color.Blue;
                Application.DoEvents();

                // デバイスを自動検出
                var port = LcdCommRevA.AutoDetectComPort();
                
                if (port != null)
                {
                    // 検出成功：自動接続を試みる
                    lblStatus.Text = $"デバイス検出: {port}";
                    lblStatus.ForeColor = Color.Green;
                    Application.DoEvents();

                    // COMポート選択を更新
                    LoadComPorts();
                    cmbComPort.SelectedItem = port;

                    // 1秒待ってから接続
                    System.Threading.Thread.Sleep(1000);

                    // 自動接続実行
                    PerformConnection(port);
                }
                else
                {
                    // 検出失敗：手動接続が必要
                    lblStatus.Text = "デバイスが見つかりません（手動で接続してください）";
                    lblStatus.ForeColor = Color.Orange;
                }
            }
            catch (Exception ex)
            {
                // エラー時は手動接続モードに
                lblStatus.Text = $"自動接続エラー: {ex.Message}";
                lblStatus.ForeColor = Color.Red;
            }
        }

        // 接続処理を実行（自動・手動共通）
        private void PerformConnection(string comPort)
        {
            try
            {
                lblStatus.Text = $"接続中... ({comPort})";
                lblStatus.ForeColor = Color.Blue;
                Application.DoEvents();

                lcdComm = new LcdCommRevA(comPort, 320, 480);
                lcdComm.Initialize();
                
                // 保存された設定を適用
                lcdComm.SetBrightness(trackBrightness.Value);
                lcdComm.SetOrientation((Orientation)cmbOrientation.SelectedIndex);
                
                // 接続直後に画面をクリアして正常な状態に
                try
                {
                    Logger.WriteInfo("画面をクリア中...");
                    lcdComm.Clear();
                    Logger.WriteInfo("画面クリア完了");
                }
                catch (Exception ex)
                {
                    Logger.WriteError("画面クリアエラー", ex);
                    // クリア失敗しても続行
                }

                // ロゴ画像を表示（設定されている場合）
                DisplayLogoIfConfigured();

                lblStatus.Text = $"接続済み ({comPort}) ✓";
                lblStatus.ForeColor = Color.Green;

                btnConnect.Enabled = false;
                btnDisconnect.Enabled = true;
                btnDisplayText.Enabled = true;
                btnClear.Enabled = true;
                btnReset.Enabled = true;
                trackBrightness.Enabled = true;
                cmbOrientation.Enabled = true;
                btnStartClock.Enabled = true;
                btnStartMarquee.Enabled = true;
                btnStartBitcoin.Enabled = true;

                // 座標入力の最大値を画面サイズに合わせる
                UpdateCoordinateLimits();

                // 自動接続時は確認メッセージを表示
                if (!btnConnect.Enabled)  // 自動接続の場合
                {
                    lblStatus.Text += " (自動接続)";
                }
                
                // 接続成功時に設定を保存
                SaveSettings();
            }
            catch (Exception ex)
            {
                lblStatus.Text = $"接続失敗: {ex.Message}";
                lblStatus.ForeColor = Color.Red;

                // 接続に失敗した場合は手動モードに
                if (lcdComm != null)
                {
                    lcdComm.Dispose();
                    lcdComm = null;
                }

                throw;  // エラーを上位に伝える
            }
        }

        private void BtnRefresh_Click(object? sender, EventArgs e)
        {
            LoadComPorts();
        }

        private void BtnAutoDetect_Click(object? sender, EventArgs e)
        {
            var port = LcdCommRevA.AutoDetectComPort();
            if (port != null)
            {
                MessageBox.Show($"COMポート {port} を検出しました", "自動検出", MessageBoxButtons.OK, MessageBoxIcon.Information);
                LoadComPorts();
                cmbComPort.SelectedItem = port;
            }
            else
            {
                MessageBox.Show("Turing Smart Screenが見つかりませんでした", "自動検出", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        private void BtnConnect_Click(object? sender, EventArgs e)
        {
            if (cmbComPort.SelectedItem == null)
            {
                MessageBox.Show("COMポートを選択してください", "エラー", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            try
            {
                string comPort = cmbComPort.SelectedItem.ToString()!;
                PerformConnection(comPort);
                
                // 手動接続時は確認メッセージを表示
                MessageBox.Show("接続に成功しました", "成功", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"接続エラー: {ex.Message}", "エラー", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void BtnDisconnect_Click(object? sender, EventArgs e)
        {
            // タイマーを停止
            StopClockTimer();
            StopMarqueeTimer();

            lcdComm?.Dispose();
            lcdComm = null;

            lblStatus.Text = "未接続";
            lblStatus.ForeColor = Color.Red;

            btnConnect.Enabled = true;
            btnDisconnect.Enabled = false;
            btnDisplayText.Enabled = false;
            btnClear.Enabled = false;
            btnReset.Enabled = false;
            trackBrightness.Enabled = false;
            cmbOrientation.Enabled = false;
            btnStartClock.Enabled = false;
            btnStopClock.Enabled = false;
            btnStartMarquee.Enabled = false;
            btnStopMarquee.Enabled = false;
            btnStartBitcoin.Enabled = false;
            btnStopBitcoin.Enabled = false;
        }

        private void BtnDisplayText_Click(object? sender, EventArgs e)
        {
            if (lcdComm == null || !lcdComm.IsConnected)
                return;

            try
            {
                string text = txtDisplayText.Text;
                int x = (int)numX.Value;
                int y = (int)numY.Value;
                int fontSize = (int)numFontSize.Value;
                Color fontColor = btnFontColor.BackColor;
                Color bgColor = btnBgColor.BackColor;

                using var font = new Font("メイリオ", fontSize, FontStyle.Bold);
                lcdComm.DisplayText(text, x, y, font, fontColor, bgColor);

                MessageBox.Show("テキストを表示しました", "成功", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"表示エラー: {ex.Message}", "エラー", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void BtnClear_Click(object? sender, EventArgs e)
        {
            if (lcdComm == null || !lcdComm.IsConnected)
                return;

            try
            {
                // すべての自動更新を停止
                bool stopped = false;
                
                if (clockTimer != null && clockTimer.Enabled)
                {
                    StopClockTimer();
                    stopped = true;
                }
                
                if (marqueeTimer != null && marqueeTimer.Enabled)
                {
                    StopMarqueeTimer();
                    stopped = true;
                }
                
                if (bitcoinTimer != null && bitcoinTimer.Enabled)
                {
                    StopBitcoinTimer();
                    stopped = true;
                }
                
                if (stopped)
                {
                    Logger.WriteInfo("画面クリアによりすべての自動更新を停止");
                }

                lcdComm.Clear();
                MessageBox.Show("画面をクリアしました", "成功", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"クリアエラー: {ex.Message}", "エラー", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        // 🆘 リセットボタン（緊急用）
        private void BtnReset_Click(object? sender, EventArgs e)
        {
            if (lcdComm == null || !lcdComm.IsConnected)
                return;

            var result = MessageBox.Show(
                "画面をハードウェアリセットします。\n" +
                "約5秒かかり、COMポートが変わる可能性があります。\n\n" +
                "実行しますか？",
                "⚠️ 確認",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Warning
            );

            if (result != DialogResult.Yes)
                return;

            try
            {
                // タイマーを全て停止
                Logger.WriteInfo("画面リセットによりすべてのタイマーを停止");
                StopClockTimer();
                StopMarqueeTimer();
                StopBitcoinTimer();

                lblStatus.Text = "リセット中...";
                lblStatus.ForeColor = Color.Orange;
                Application.DoEvents();

                string oldPort = cmbComPort.SelectedItem?.ToString() ?? "不明";

                // リセットを実行
                lcdComm.Reset();

                lblStatus.Text = "再接続中...";
                Application.DoEvents();

                // 再初期化
                lcdComm.Initialize();  // ← 修正
                lcdComm.SetBrightness(trackBrightness.Value);
                lcdComm.SetOrientation((Orientation)cmbOrientation.SelectedIndex);

                // 座標入力の最大値を更新
                UpdateCoordinateLimits();

                // 画面をクリア（黒で塗りつぶし）
                using var clearBitmap = new Bitmap(lcdComm.Width, lcdComm.Height);
                using var g = Graphics.FromImage(clearBitmap);
                g.Clear(Color.Black);
                lcdComm.DisplayBitmap(clearBitmap, 0, 0);

                lblStatus.Text = $"リセット完了 ({oldPort})";
                lblStatus.ForeColor = Color.Green;

                MessageBox.Show(
                    "ハードウェアリセットが完了しました。\n" +
                    "画面が正常に戻っているか確認してください。\n\n" +
                    "まだ問題がある場合は、USBケーブルを抜き差ししてください。",
                    "✅ リセット完了",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information
                );
            }
            catch (Exception ex)
            {
                lblStatus.Text = "リセット失敗";
                lblStatus.ForeColor = Color.Red;

                MessageBox.Show(
                    $"リセットエラー: {ex.Message}\n\n" +
                    "USBケーブルを抜き差しして、再接続してください。",
                    "❌ エラー",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error
                );

                // 接続を切断
                BtnDisconnect_Click(null, EventArgs.Empty);
            }
        }

        private void TrackBrightness_ValueChanged(object? sender, EventArgs e)
        {
            lblBrightnessValue.Text = $"{trackBrightness.Value}%";

            if (lcdComm != null && lcdComm.IsConnected)
            {
                try
                {
                    lcdComm.SetBrightness(trackBrightness.Value);
                    
                    // 設定を保存
                    SaveSettings();
                }
                catch { }
            }
        }

        private void CmbOrientation_SelectedIndexChanged(object? sender, EventArgs e)
        {
            if (lcdComm == null || !lcdComm.IsConnected)
                return;

            try
            {
                var orientation = (Orientation)cmbOrientation.SelectedIndex;
                
                // 即座に画面の向きを変更
                lcdComm.SetOrientation(orientation);
                
                // 座標入力の最大値を更新（画面サイズに合わせる）
                UpdateCoordinateLimits();
                
                // 設定を保存
                SaveSettings();
                
                // 確認メッセージ（ステータスバーに表示）
                lblStatus.Text = $"接続済み (COM{cmbComPort.SelectedItem}) ✓ - 向き変更: {cmbOrientation.SelectedItem} ({lcdComm.Width}x{lcdComm.Height})";
                lblStatus.ForeColor = Color.Green;
            }
            catch (Exception ex)
            {
                MessageBox.Show($"向き変更エラー: {ex.Message}", "エラー", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        // 座標入力の最大値を現在の画面サイズに更新
        private void UpdateCoordinateLimits()
        {
            if (lcdComm == null)
                return;

            // X座標の最大値を画面幅に設定
            numX.Maximum = lcdComm.Width;
            
            // Y座標の最大値を画面高さに設定
            numY.Maximum = lcdComm.Height;
            
            // 現在の値が最大値を超えている場合は調整
            if (numX.Value > numX.Maximum)
                numX.Value = numX.Maximum - 50;  // 端から少し内側
            
            if (numY.Value > numY.Maximum)
                numY.Value = numY.Maximum - 50;
        }

        private void BtnFontColor_Click(object? sender, EventArgs e)
        {
            using var dlg = new ColorDialog { Color = btnFontColor.BackColor };
            if (dlg.ShowDialog() == DialogResult.OK)
            {
                btnFontColor.BackColor = dlg.Color;
            }
        }

        private void BtnBgColor_Click(object? sender, EventArgs e)
        {
            using var dlg = new ColorDialog { Color = btnBgColor.BackColor };
            if (dlg.ShowDialog() == DialogResult.OK)
            {
                btnBgColor.BackColor = dlg.Color;
            }
        }

        // ロゴ画像選択
        private void BtnSelectLogo_Click(object? sender, EventArgs e)
        {
            using var dlg = new OpenFileDialog
            {
                Title = "起動時ロゴ画像を選択",
                Filter = "画像ファイル|*.png;*.jpg;*.jpeg;*.bmp;*.gif|すべてのファイル|*.*",
                CheckFileExists = true
            };

            if (dlg.ShowDialog() == DialogResult.OK)
            {
                txtLogoPath.Text = dlg.FileName;
                settings.LogoImagePath = dlg.FileName;
                SaveSettings();
                MessageBox.Show("ロゴ画像を設定しました。\n次回接続時から表示されます。", "設定完了", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
        }

        // ロゴ画像を表示（設定されている場合）
        private void DisplayLogoIfConfigured()
        {
            if (lcdComm == null || !lcdComm.IsConnected)
                return;

            // ロゴ画像パスが設定されているかチェック
            if (string.IsNullOrWhiteSpace(settings.LogoImagePath))
                return;

            // ファイルが存在するかチェック
            if (!File.Exists(settings.LogoImagePath))
            {
                System.Diagnostics.Debug.WriteLine($"ロゴ画像が見つかりません: {settings.LogoImagePath}");
                return;
            }

            try
            {
                // ステータスを更新
                lblStatus.Text = "ロゴを表示中...";
                lblStatus.ForeColor = Color.Blue;
                Application.DoEvents();

                // 画像を読み込む
                using var originalImage = Image.FromFile(settings.LogoImagePath);
                
                // 画面サイズに合わせてリサイズ（アスペクト比を維持）
                int targetWidth = lcdComm.Width;
                int targetHeight = lcdComm.Height;
                
                // アスペクト比を計算
                float aspectRatio = (float)originalImage.Width / originalImage.Height;
                float screenAspectRatio = (float)targetWidth / targetHeight;
                
                int displayWidth, displayHeight;
                if (aspectRatio > screenAspectRatio)
                {
                    // 画像の方が横長 → 幅を基準にリサイズ
                    displayWidth = targetWidth;
                    displayHeight = (int)(targetWidth / aspectRatio);
                }
                else
                {
                    // 画像の方が縦長 → 高さを基準にリサイズ
                    displayHeight = targetHeight;
                    displayWidth = (int)(targetHeight * aspectRatio);
                }

                // 中央配置のための座標を計算
                int x = (targetWidth - displayWidth) / 2;
                int y = (targetHeight - displayHeight) / 2;

                // 白背景の画面全体ビットマップを作成
                using var fullScreenBitmap = new Bitmap(targetWidth, targetHeight);
                using (var graphics = Graphics.FromImage(fullScreenBitmap))
                {
                    // 背景を白で塗りつぶし
                    graphics.Clear(Color.White);
                    
                    // その上にロゴを描画（高品質リサイズ）
                    graphics.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.HighQualityBicubic;
                    graphics.DrawImage(originalImage, x, y, displayWidth, displayHeight);
                }

                // 一度に表示（白背景+ロゴ）
                lcdComm.DisplayBitmap(fullScreenBitmap, 0, 0);

                // 2秒待機
                System.Threading.Thread.Sleep(2000);

                // 画面をクリア（Clearコマンドを使用）
                lcdComm.Clear();

                Logger.WriteInfo("ロゴ表示完了");
            }
            catch (Exception ex)
            {
                // エラーが発生しても接続処理は継続
                Logger.WriteError("ロゴ表示エラー", ex);
            }
        }

        // システムモニター開始
        private void BtnStartClock_Click(object? sender, EventArgs e)
        {
            if (lcdComm == null || !lcdComm.IsConnected)
                return;

            // まず背景をクリア（黒色）
            try
            {
                using var bg = new Bitmap(lcdComm.Width, lcdComm.Height);
                using var g = Graphics.FromImage(bg);
                g.Clear(Color.Black);
                lcdComm.DisplayBitmap(bg, 0, 0);
            }
            catch { }

            // CPU使用率カウンターを初期化
            try
            {
                cpuCounter = new System.Diagnostics.PerformanceCounter("Processor", "% Processor Time", "_Total");
                cpuCounter.NextValue(); // 最初の呼び出しは0を返すので捨てる
            }
            catch
            {
                cpuCounter = null; // 失敗した場合はnull
            }

            // LibreHardwareMonitorを初期化
            try
            {
                Logger.WriteInfo("Initializing LibreHardwareMonitor...");
                computer = new Computer
                {
                    IsCpuEnabled = true,
                    IsGpuEnabled = false,
                    IsMemoryEnabled = false,
                    IsMotherboardEnabled = false,
                    IsControllerEnabled = false,
                    IsNetworkEnabled = false,
                    IsStorageEnabled = false
                };
                computer.Open();
                Logger.WriteInfo($"LibreHardwareMonitor initialized. Hardware count: {computer.Hardware.Count}");
                
                // 検出されたハードウェアをログ出力
                foreach (var hardware in computer.Hardware)
                {
                    Logger.WriteInfo($"Detected hardware: {hardware.Name} ({hardware.HardwareType})");
                }
            }
            catch (Exception ex)
            {
                Logger.WriteError("LibreHardwareMonitor initialization failed", ex);
                computer = null; // 失敗した場合はnull
            }

            // タイマー初期化
            updateCount = 0;
            updateStartTime = DateTime.Now;
            updateTimes.Clear();

            clockTimer = new System.Windows.Forms.Timer { Interval = 100 }; // 100msごとに更新（最速）
            clockTimer.Tick += ClockTimer_Tick;
            clockTimer.Start();

            btnStartClock.Enabled = false;
            btnStopClock.Enabled = true;
            lblClockStatus.Text = "モニター実行中...";
            lblClockStatus.ForeColor = Color.Green;
        }

        // システムモニター停止
        private void BtnStopClock_Click(object? sender, EventArgs e)
        {
            StopClockTimer();
        }

        private void StopClockTimer()
        {
            if (clockTimer != null)
            {
                clockTimer.Stop();
                clockTimer.Tick -= ClockTimer_Tick; // イベントハンドラを解除
                clockTimer.Dispose();
                clockTimer = null;
            }

            // CPUカウンターを破棄
            if (cpuCounter != null)
            {
                cpuCounter.Dispose();
                cpuCounter = null;
            }

            // LibreHardwareMonitorを破棄
            if (computer != null)
            {
                computer.Close();
                computer = null;
            }

            // UIを安全に更新
            if (InvokeRequired)
            {
                Invoke(new Action(() =>
                {
                    btnStartClock.Enabled = true;
                    btnStopClock.Enabled = false;
                    lblClockStatus.Text = "停止中";
                    lblClockStatus.ForeColor = Color.Gray;
                }));
            }
            else
            {
                btnStartClock.Enabled = true;
                btnStopClock.Enabled = false;
                lblClockStatus.Text = "停止中";
                lblClockStatus.ForeColor = Color.Gray;
            }
        }

        // システムモニター更新タイマー
        private async void ClockTimer_Tick(object? sender, EventArgs e)
        {
            if (lcdComm == null || !lcdComm.IsConnected)
            {
                return;
            }

            // タイマーを一時停止（処理中の重複実行を防ぐ）
            if (clockTimer != null)
                clockTimer.Enabled = false;

            try
            {
                var startTime = DateTime.Now;

                // 別スレッドで処理を実行（UIをブロックしない）
                await Task.Run(() =>
                {
                    try
                    {
                        // データ取得
                float cpuUsage = 0;
                if (cpuCounter != null)
                {
                    try
                    {
                        cpuUsage = cpuCounter.NextValue();
                            }
                            catch { }
                        }

                double memoryUsagePercent = 0;
                try
                {
                    using var availableMemCounter = new System.Diagnostics.PerformanceCounter("Memory", "Available MBytes");
                    float availableMB = availableMemCounter.NextValue();
                            var gcInfo = GC.GetGCMemoryInfo();
                            float totalMemoryMB = gcInfo.TotalAvailableMemoryBytes / 1024f / 1024f;
                            if (totalMemoryMB > 0)
                            {
                    memoryUsagePercent = ((totalMemoryMB - availableMB) / totalMemoryMB) * 100;
                            }
                            else
                            {
                                memoryUsagePercent = ((16384f - availableMB) / 16384f) * 100;
                            }
                }
                catch
                {
                            var process = System.Diagnostics.Process.GetCurrentProcess();
                            memoryUsagePercent = process.WorkingSet64 / (16L * 1024 * 1024 * 1024) * 100;
                            if (memoryUsagePercent > 100) memoryUsagePercent = 50;
                        }

                        string cpuTemp = GetCpuTemperature();

                        // かっこいい表示を作成
                        DrawSystemMonitor(cpuUsage, memoryUsagePercent, cpuTemp);
                    }
                    catch (ObjectDisposedException)
                    {
                        // オブジェクトが破棄済みの場合は何もしない
                    }
                });

                // 更新時間を計測
                var endTime = DateTime.Now;
                double elapsed = (endTime - startTime).TotalMilliseconds;
                updateTimes.Add(elapsed);
                updateCount++;

                // 統計表示（UIスレッドで実行、軽量）
                double avgTime = updateTimes.Average();
                double fps = 1000.0 / avgTime;
                        lblUpdateStats.Text = $"更新回数: {updateCount} / 平均速度: {avgTime:F1}ms ({fps:F1} fps相当)";
            }
            catch (ObjectDisposedException)
            {
                // オブジェクトが破棄済みの場合は静かに終了
                return;
            }
            catch (Exception ex)
            {
                try
                        {
                            lblClockStatus.Text = $"エラー: {ex.Message}";
                            lblClockStatus.ForeColor = Color.Red;
                }
                catch { }
                StopClockTimer();
                return;
            }
            finally
            {
                // タイマーを再開（まだ動作中の場合のみ）
                if (clockTimer != null)
                {
                    try
                    {
                        clockTimer.Enabled = true;
                    }
                    catch { }
                }
            }
        }

        // マーキー開始
        private void BtnStartMarquee_Click(object? sender, EventArgs e)
        {
            if (lcdComm == null || !lcdComm.IsConnected)
                return;

            if (string.IsNullOrWhiteSpace(txtMarqueeText.Text))
            {
                MessageBox.Show("流すテキストを入力してください", "エラー", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            // 背景をクリア
            try
            {
                using var bg = new Bitmap(lcdComm.Width, lcdComm.Height);
                using var g = Graphics.FromImage(bg);
                g.Clear(Color.Black);
                lcdComm.DisplayBitmap(bg, 0, 0);
            }
            catch { }

            marqueeX = lcdComm.Width; // 右端からスタート
            isMarqueeRunning = true;

            marqueeTimer = new System.Windows.Forms.Timer { Interval = (int)numMarqueeSpeed.Value };
            marqueeTimer.Tick += MarqueeTimer_Tick;
            marqueeTimer.Start();

            btnStartMarquee.Enabled = false;
            btnStopMarquee.Enabled = true;
            txtMarqueeText.Enabled = false;
            numMarqueeSpeed.Enabled = false;
        }

        // マーキー停止
        private void BtnStopMarquee_Click(object? sender, EventArgs e)
        {
            StopMarqueeTimer();
        }

        private void StopMarqueeTimer()
        {
            // まずフラグをfalseにして、Tick処理を止める
            isMarqueeRunning = false;

            if (marqueeTimer != null)
            {
                marqueeTimer.Stop();
                marqueeTimer.Tick -= MarqueeTimer_Tick; // イベントハンドラを解除
                marqueeTimer.Dispose();
                marqueeTimer = null;
            }

            // UIを安全に更新
            if (InvokeRequired)
            {
                Invoke(new Action(() =>
                {
                    btnStartMarquee.Enabled = true;
                    btnStopMarquee.Enabled = false;
                    txtMarqueeText.Enabled = true;
                    numMarqueeSpeed.Enabled = true;
                }));
            }
            else
            {
                btnStartMarquee.Enabled = true;
                btnStopMarquee.Enabled = false;
                txtMarqueeText.Enabled = true;
                numMarqueeSpeed.Enabled = true;
            }
        }

        // マーキー更新タイマー
        private void MarqueeTimer_Tick(object? sender, EventArgs e)
        {
            // 最初にフラグをチェック（停止要求があれば即座に終了）
            if (!isMarqueeRunning || lcdComm == null || !lcdComm.IsConnected)
            {
                return;
            }

            // タイマーを一時停止（処理中の重複実行を防ぐ）
            if (marqueeTimer != null)
                marqueeTimer.Enabled = false;

            try
            {
                // 再度フラグをチェック
                if (!isMarqueeRunning)
                    return;

                string text = txtMarqueeText.Text;
                using var font = new Font("メイリオ", 28, FontStyle.Bold);

                // テキストサイズを取得
                using var measureBitmap = new Bitmap(1, 1);
                using var measureGraphics = Graphics.FromImage(measureBitmap);
                var textSize = measureGraphics.MeasureString(text, font);
                int textWidth = (int)Math.Ceiling(textSize.Width) + 10;  // 余裕を持たせる
                int textHeight = (int)Math.Ceiling(textSize.Height) + 10;

                int y = lcdComm.Height / 2 - textHeight / 2;

                // 画面外に完全に出たら右端に戻る
                if (marqueeX < -textWidth - 20)
                {
                    // 画面をクリア（黒で塗りつぶし）
                    using var clearBitmap = new Bitmap(lcdComm.Width, lcdComm.Height);
                    using var g = Graphics.FromImage(clearBitmap);
                    g.Clear(Color.Black);
                    
                    if (!isMarqueeRunning)
                        return;
                    
                    lcdComm.DisplayBitmap(clearBitmap, 0, 0);
                    marqueeX = lcdComm.Width;
                    
                    // 少し待つ
                    Thread.Sleep(10);
                }

                // フラグチェック（表示前）
                if (!isMarqueeRunning)
                    return;

                // ✅ 修正：DisplayTextを使用（DisplayBitmapが負の座標を処理できるように修正済み）
                // DisplayTextは内部でDisplayBitmapを呼ぶので、負の座標も安全
                lcdComm.DisplayText(
                    text, 
                    marqueeX,  // そのまま渡す（負の値でもOK）
                    y, 
                    font, 
                    Color.White, 
                    Color.Black
                );

                // X座標を左に移動
                marqueeX -= 3;
            }
            catch (ObjectDisposedException)
            {
                // オブジェクトが破棄済みの場合は静かに終了
                return;
            }
            catch (Exception ex)
            {
                // 実行中フラグがfalseなら（停止中なら）エラー表示しない
                if (isMarqueeRunning)
                {
                    try
                    {
                        MessageBox.Show($"マーキーエラー: {ex.Message}",
                            "エラー",
                            MessageBoxButtons.OK,
                            MessageBoxIcon.Error);
                    }
                    catch { }
                    
                    // エラー時は停止
                    StopMarqueeTimer();
                }
            }
            finally
            {
                // タイマーを再開（まだ実行中の場合のみ）
                if (marqueeTimer != null && isMarqueeRunning)
                {
                    try
                    {
                        marqueeTimer.Enabled = true;
                    }
                    catch { }
                }
            }
        }

        // ビットコインモニター開始
        private async void BtnStartBitcoin_Click(object? sender, EventArgs e)
        {
            if (lcdComm == null || !lcdComm.IsConnected)
                return;

            btnStartBitcoin.Enabled = false;
            btnStopBitcoin.Enabled = true;
            lblBitcoinStatus.Text = "全時間足のデータ取得中...";
            lblBitcoinStatus.ForeColor = Color.Blue;
            Application.DoEvents();

            // 履歴をクリア
            bitcoinMonitor.ClearHistory();
            currentTimeFrameIndex = 0;

            // 最初の価格を取得
            var price = await bitcoinMonitor.FetchCurrentPriceAsync();
            
            // 全ての時間足のOHLCデータを取得
            bool allSuccess = true;
            foreach (var timeFrame in timeFrames)
            {
                lblBitcoinStatus.Text = $"データ取得中: {BitcoinMonitor.GetTimeFrameName(timeFrame)}...";
                Application.DoEvents();
                
                var success = await bitcoinMonitor.FetchOhlcDataAsync(timeFrame);
                if (!success)
                {
                    allSuccess = false;
                }
                
                // API制限を避けるため少し待機
                await Task.Delay(500);
            }

            // 最初の時間足で表示
            currentTimeFrameIndex = 0;
            await bitcoinMonitor.FetchOhlcDataAsync(timeFrames[currentTimeFrameIndex]);
            
            if (price != null || allSuccess)
            {
                UpdateBitcoinDisplay();
            }

            // 価格更新タイマーを開始（現在価格用 - 60秒ごと）
            // CoinGecko無料プランの制限: 10-50 calls/minute
            // 安全のため60秒間隔（1 call/minute）
            bitcoinTimer = new System.Windows.Forms.Timer { Interval = 60000 };  // 60秒
            bitcoinTimer.Tick += BitcoinTimer_Tick;
            bitcoinTimer.Start();

            // 時間足切り替えタイマーを開始（5秒ごと）
            // キャッシュされたデータを使うのでAPI制限に影響なし
            timeFrameSwitchTimer = new System.Windows.Forms.Timer { Interval = 5000 };  // 5秒
            timeFrameSwitchTimer.Tick += TimeFrameSwitchTimer_Tick;
            timeFrameSwitchTimer.Start();

            lblBitcoinStatus.Text = $"監視中... (価格は60秒ごと、時間足は5秒ごとに切り替え)";
            lblBitcoinStatus.ForeColor = Color.Green;
        }

        // ビットコインモニター停止
        private void BtnStopBitcoin_Click(object? sender, EventArgs e)
        {
            StopBitcoinTimer();
        }

        private void StopBitcoinTimer()
        {
            if (bitcoinTimer != null)
            {
                bitcoinTimer.Stop();
                bitcoinTimer.Tick -= BitcoinTimer_Tick;
                bitcoinTimer.Dispose();
                bitcoinTimer = null;
            }

            if (timeFrameSwitchTimer != null)
            {
                timeFrameSwitchTimer.Stop();
                timeFrameSwitchTimer.Tick -= TimeFrameSwitchTimer_Tick;
                timeFrameSwitchTimer.Dispose();
                timeFrameSwitchTimer = null;
            }

            if (InvokeRequired)
            {
                Invoke(new Action(() =>
                {
                    btnStartBitcoin.Enabled = true;
                    btnStopBitcoin.Enabled = false;
                    lblBitcoinStatus.Text = "停止中";
                    lblBitcoinStatus.ForeColor = Color.Gray;
                }));
            }
            else
            {
                btnStartBitcoin.Enabled = true;
                btnStopBitcoin.Enabled = false;
                lblBitcoinStatus.Text = "停止中";
                lblBitcoinStatus.ForeColor = Color.Gray;
            }
        }

        // 時間足切り替えタイマー（5秒ごと）
        private void TimeFrameSwitchTimer_Tick(object? sender, EventArgs e)
        {
            if (lcdComm == null || !lcdComm.IsConnected)
            {
                StopBitcoinTimer();
                return;
            }

            try
            {
                // 次の時間足に切り替え（キャッシュされたデータを使用 - API呼び出しなし）
                currentTimeFrameIndex = (currentTimeFrameIndex + 1) % timeFrames.Length;
                var timeFrame = timeFrames[currentTimeFrameIndex];
                
                // CurrentTimeFrameを更新
                bitcoinMonitor.CurrentTimeFrame = timeFrame;

                // 画面を更新（キャッシュデータを使うのでAPI呼び出しなし）
                UpdateBitcoinDisplay();

                // ステータスを更新
                string timeFrameName = BitcoinMonitor.GetTimeFrameName(timeFrame);
                if (bitcoinMonitor.LatestPrice != null)
                {
                    var price = bitcoinMonitor.LatestPrice;
                    lblBitcoinStatus.Text = $"{timeFrameName} - ${price.PriceUsd:N0} (¥{price.PriceJpy:N0}) - 最終更新: {price.Timestamp:HH:mm:ss}";
                }
                else
                {
                    lblBitcoinStatus.Text = $"{timeFrameName}で表示中";
                }
                lblBitcoinStatus.ForeColor = Color.Green;
            }
            catch (Exception ex)
            {
                lblBitcoinStatus.Text = $"切り替えエラー: {ex.Message}";
                lblBitcoinStatus.ForeColor = Color.Red;
            }
        }

        // ビットコイン価格更新タイマー
        private async void BitcoinTimer_Tick(object? sender, EventArgs e)
        {
            if (lcdComm == null || !lcdComm.IsConnected)
            {
                StopBitcoinTimer();
                return;
            }

            // タイマーを一時停止
            if (bitcoinTimer != null)
                bitcoinTimer.Enabled = false;

            try
            {
                // 現在価格を更新
                var price = await bitcoinMonitor.FetchCurrentPriceAsync();
                
                if (price != null)
                {
                    // 全画面を更新（価格 + チャート）
                    UpdateBitcoinDisplay();

                    // ステータスを更新
                    string timeFrameName = BitcoinMonitor.GetTimeFrameName(bitcoinMonitor.CurrentTimeFrame);
                    lblBitcoinStatus.Text = $"{timeFrameName} - ${price.PriceUsd:N0} (¥{price.PriceJpy:N0}) - 更新: {price.Timestamp:HH:mm:ss}";
                    lblBitcoinStatus.ForeColor = Color.Green;
                }
                else
                {
                    lblBitcoinStatus.Text = "価格取得エラー（次回リトライ）";
                    lblBitcoinStatus.ForeColor = Color.Orange;
                }
            }
            catch (Exception ex)
            {
                lblBitcoinStatus.Text = $"エラー: {ex.Message}";
                lblBitcoinStatus.ForeColor = Color.Red;
            }
            finally
            {
                // タイマーを再開
                if (bitcoinTimer != null)
                {
                    try
                    {
                        bitcoinTimer.Enabled = true;
                    }
                    catch { }
                }
            }
        }

        // ビットコイン表示を更新
        private void UpdateBitcoinDisplay()
        {
            if (lcdComm == null || !lcdComm.IsConnected)
                return;

            var latestPrice = bitcoinMonitor.LatestPrice;
            if (latestPrice == null)
                return;

            try
            {
                int headerHeight = 0;
                
                // 上部に横一列で情報を表示
                if (chkShowPrice.Checked)
                {
                    // BTC/USDタイトル（左上、少し小さく）
                    using var titleFont = new Font("メイリオ", 24, FontStyle.Bold);
                    lcdComm.DisplayText("BTC/USD", 5, 5, titleFont, Color.White, Color.Black);

                    // 価格をコンパクトに表示（タイトルの右、さらに右寄り）
                    using var priceBitmap = ChartRenderer.CreateCompactPriceDisplay(
                        latestPrice.PriceUsd,
                        latestPrice.PriceJpy,
                        latestPrice.Change24h,
                        Color.Black
                    );

                    // タイトルの幅を計算して、その右に配置
                    int priceX = 180;  // さらに右に
                    lcdComm.DisplayBitmap(priceBitmap, priceX, 5);
                    
                    headerHeight = 65;  // ヘッダー高さ（大きくなったので調整）
                }

                // ローソク足チャートを表示（移動平均線付き）
                var ohlcData = bitcoinMonitor.GetCurrentOhlcData(30);
                
                if (chkShowChart.Checked && ohlcData.Count >= 1)
                {
                    // チャート配置
                    int chartX = 5;
                    int chartY = chkShowPrice.Checked ? headerHeight : 5;
                    int chartWidth = lcdComm.Width - 10;
                    int chartHeight = lcdComm.Height - chartY - 5;  // 残り全て

                    // 時間足の名称を取得
                    string timeFrameName = BitcoinMonitor.GetTimeFrameName(bitcoinMonitor.CurrentTimeFrame);

                    using var chartBitmap = ChartRenderer.DrawCandlestickChart(
                        ohlcData,
                        chartWidth,
                        chartHeight,
                        Color.LimeGreen,      // 陽線（上昇）: 緑
                        Color.Red,            // 陰線（下降）: 赤
                        Color.Black,          // 背景: 黒
                        Color.DarkGray,       // グリッド: 濃いグレー
                        showGrid: true,
                        showMA: true,         // 移動平均線を表示
                        timeFrameName: timeFrameName  // 時間足名を表示
                    );

                    lcdComm.DisplayBitmap(chartBitmap, chartX, chartY);
                }
            }
            catch (Exception ex)
            {
                Logger.WriteError("Bitcoin display error", ex);
            }
        }

        // CPU温度を取得（LibreHardwareMonitor使用）
        private string GetCpuTemperature()
        {
            if (computer == null)
            {
                Logger.WriteDebug("GetCpuTemperature: computer is null");
                return "N/A";
            }

            try
            {
                foreach (var hardware in computer.Hardware)
                {
                    Logger.WriteDebug($"Hardware: {hardware.Name}, Type: {hardware.HardwareType}");
                    
                    if (hardware.HardwareType == HardwareType.Cpu)
                    {
                        hardware.Update();
                        
                        Logger.WriteDebug($"CPU found: {hardware.Name}");
                        
                        // すべてのセンサーをログ出力
                        foreach (var sensor in hardware.Sensors)
                        {
                            Logger.WriteDebug($"  Sensor: {sensor.Name}, Type: {sensor.SensorType}, Value: {sensor.Value}");
                        }
                        
                        // CPU Package温度を優先的に取得
                        foreach (var sensor in hardware.Sensors)
                        {
                            if (sensor.SensorType == SensorType.Temperature && 
                                sensor.Name.Contains("Package"))
                            {
                                if (sensor.Value.HasValue)
                                {
                                    Logger.WriteDebug($"Package temp found: {sensor.Value.Value}");
                                    return $"{sensor.Value.Value:F0}°C";
                                }
                            }
                        }
                        
                        // Package温度がない場合は最初の温度センサーを使用
                        foreach (var sensor in hardware.Sensors)
                        {
                            if (sensor.SensorType == SensorType.Temperature)
                            {
                                if (sensor.Value.HasValue)
                                {
                                    Logger.WriteDebug($"First temp sensor found: {sensor.Value.Value}");
                                    return $"{sensor.Value.Value:F0}°C";
                                }
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Logger.WriteError("GetCpuTemperature error", ex);
            }

            Logger.WriteDebug("GetCpuTemperature: No temperature found");
            return "N/A";
        }

        // システムモニター画面を描画（かっこいいデザイン）
        private void DrawSystemMonitor(float cpuUsage, double memoryUsage, string cpuTemp)
        {
            if (lcdComm == null || !lcdComm.IsConnected)
                return;

            try
            {
                // 画面全体のビットマップを作成
                using var canvas = new Bitmap(lcdComm.Width, lcdComm.Height);
                using var g = Graphics.FromImage(canvas);
                
                // 高品質描画設定
                g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
                g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAlias;
                
                // 背景を黒で塗りつぶし
                g.Clear(Color.Black);

                int margin = 15;
                int currentY = margin;

                // ========== 時刻表示 ==========
                string timeText = DateTime.Now.ToString("HH:mm:ss");
                
                // 日付と曜日を日本語で表示（例：2025年10月19日　日曜日）
                string[] dayOfWeekNames = { "日曜日", "月曜日", "火曜日", "水曜日", "木曜日", "金曜日", "土曜日" };
                string dayOfWeek = dayOfWeekNames[(int)DateTime.Now.DayOfWeek];
                string dateText = $"{DateTime.Now.Year}年{DateTime.Now.Month}月{DateTime.Now.Day}日　{dayOfWeek}";
                
                using (var timeFont = new Font("Consolas", 56, FontStyle.Bold))
                using (var dateBrush = new SolidBrush(Color.FromArgb(100, 150, 200)))
                using (var timeBrush = new SolidBrush(Color.FromArgb(0, 200, 255)))
                {
                    // 日付を小さく表示
                    using var dateFont = new Font("メイリオ", 14);
                    g.DrawString(dateText, dateFont, dateBrush, margin, currentY);
                    currentY += 22;
                    
                    // 時刻を大きく表示
                    g.DrawString(timeText, timeFont, timeBrush, margin, currentY);
                    currentY += 70;  // 時刻のフォントサイズ分確保
                }

                // 区切り線（時刻の下に少し余裕を持たせる）
                currentY += 5;
                using (var linePen = new Pen(Color.FromArgb(50, 50, 80), 2))
                {
                    g.DrawLine(linePen, margin, currentY, lcdComm.Width - margin, currentY);
                    currentY += 15;
                }

                // ========== CPU使用率 ==========
                DrawMetricBar(g, "CPU使用率", cpuUsage, "%", margin, currentY, lcdComm.Width - margin * 2, 
                    Color.FromArgb(0, 255, 100), Color.FromArgb(255, 50, 50));
                currentY += 65;

                // ========== CPU温度 ==========
                // 温度から数値を抽出
                float tempValue = 0;
                if (cpuTemp != "N/A" && cpuTemp.Contains("°C"))
                {
                    string numStr = cpuTemp.Replace("°C", "").Trim();
                    float.TryParse(numStr, out tempValue);
                }
                
                DrawTemperatureBar(g, "CPU温度", cpuTemp, margin, currentY, lcdComm.Width - margin * 2, tempValue);
                currentY += 65;

                // ========== メモリ使用率 ==========
                DrawMetricBar(g, "メモリ使用率", memoryUsage, "%", margin, currentY, lcdComm.Width - margin * 2,
                    Color.FromArgb(255, 200, 0), Color.FromArgb(255, 50, 50));

                // 一度に表示
                lcdComm.DisplayBitmap(canvas, 0, 0);
            }
            catch (Exception ex)
            {
                Logger.WriteError("DrawSystemMonitor error", ex);
            }
        }

        // メトリックバーを描画
        private void DrawMetricBar(Graphics g, string label, double value, string unit, int x, int y, int width, Color lowColor, Color highColor)
        {
            int barHeight = 30;
            int labelWidth = 120;  // ラベル幅
            int labelMargin = 20;  // ラベルとバーの間の余白
            int valueWidth = 100;
            int barWidth = width - labelWidth - labelMargin - valueWidth - 10;

            // ラベル描画
            using (var labelFont = new Font("メイリオ", 16, FontStyle.Bold))
            using (var labelBrush = new SolidBrush(Color.White))
            {
                g.DrawString(label, labelFont, labelBrush, x, y + 6);
            }

            // バー背景（ラベルの右に余白を持たせる）
            int barX = x + labelWidth + labelMargin;
            using (var bgBrush = new SolidBrush(Color.FromArgb(30, 30, 40)))
            {
                g.FillRectangle(bgBrush, barX, y, barWidth, barHeight);
            }

            // バー（使用率に応じて色が変わる）
            if (value > 0)
            {
                int fillWidth = (int)(barWidth * Math.Min(value, 100) / 100);
                
                // 色を使用率に応じて補間
                float ratio = (float)Math.Min(value, 100) / 100f;
                int r = (int)(lowColor.R + (highColor.R - lowColor.R) * ratio);
                int gr = (int)(lowColor.G + (highColor.G - lowColor.G) * ratio);
                int b = (int)(lowColor.B + (highColor.B - lowColor.B) * ratio);
                
                using (var fillBrush = new SolidBrush(Color.FromArgb(r, gr, b)))
                {
                    g.FillRectangle(fillBrush, barX, y, fillWidth, barHeight);
                }
            }

            // バー枠線
            using (var borderPen = new Pen(Color.FromArgb(80, 80, 100), 2))
            {
                g.DrawRectangle(borderPen, barX, y, barWidth, barHeight);
            }

            // 値表示
            string valueText = $"{value:F1}{unit}";
            using (var valueFont = new Font("Consolas", 18, FontStyle.Bold))
            using (var valueBrush = new SolidBrush(Color.White))
            {
                var valueSize = g.MeasureString(valueText, valueFont);
                g.DrawString(valueText, valueFont, valueBrush, x + width - valueSize.Width, y + 5);
            }
        }

        // 温度バーを描画
        private void DrawTemperatureBar(Graphics g, string label, string tempText, int x, int y, int width, float tempValue)
        {
            int barHeight = 30;
            int labelWidth = 120;  // ラベル幅
            int labelMargin = 20;  // ラベルとバーの間の余白
            int valueWidth = 100;
            int barWidth = width - labelWidth - labelMargin - valueWidth - 10;

            // ラベル描画
            using (var labelFont = new Font("メイリオ", 16, FontStyle.Bold))
            using (var labelBrush = new SolidBrush(Color.White))
            {
                g.DrawString(label, labelFont, labelBrush, x, y + 6);
            }

            // バー背景（ラベルの右に余白を持たせる）
            int barX = x + labelWidth + labelMargin;
            using (var bgBrush = new SolidBrush(Color.FromArgb(30, 30, 40)))
            {
                g.FillRectangle(bgBrush, barX, y, barWidth, barHeight);
            }

            // 温度バー（20°C〜100°Cの範囲で表示）
            if (tempValue > 0)
            {
                float normalizedTemp = Math.Max(0, Math.Min((tempValue - 20) / 80f, 1f));
                int fillWidth = (int)(barWidth * normalizedTemp);
                
                // 温度に応じた色（青→緑→黄→赤）
                Color barColor;
                if (tempValue < 50)
                {
                    barColor = Color.FromArgb(0, 200, 255); // 青
                }
                else if (tempValue < 70)
                {
                    barColor = Color.FromArgb(0, 255, 100); // 緑
                }
                else if (tempValue < 85)
                {
                    barColor = Color.FromArgb(255, 200, 0); // 黄
                }
                else
                {
                    barColor = Color.FromArgb(255, 50, 50); // 赤
                }
                
                using (var fillBrush = new SolidBrush(barColor))
                {
                    g.FillRectangle(fillBrush, barX, y, fillWidth, barHeight);
                }
            }

            // バー枠線
            using (var borderPen = new Pen(Color.FromArgb(80, 80, 100), 2))
            {
                g.DrawRectangle(borderPen, barX, y, barWidth, barHeight);
            }

            // 値表示
            using (var valueFont = new Font("Consolas", 18, FontStyle.Bold))
            using (var valueBrush = new SolidBrush(Color.White))
            {
                var valueSize = g.MeasureString(tempText, valueFont);
                g.DrawString(tempText, valueFont, valueBrush, x + width - valueSize.Width, y + 5);
            }
        }


        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            // 終了時に設定を保存
            SaveSettings();
            
            StopClockTimer();
            StopMarqueeTimer();
            StopBitcoinTimer();
            bitcoinMonitor?.Dispose();
            lcdComm?.Dispose();
            computer?.Close();
            base.OnFormClosing(e);
        }
    }
}


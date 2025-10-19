using System.Runtime.InteropServices;

namespace TuringScreenTest
{
    internal static class Program
    {
        // コンソールウィンドウを隠すためのWin32 API
        [DllImport("kernel32.dll")]
        static extern bool FreeConsole();
        
        [STAThread]
        static void Main(string[] args)
        {
            // ログ初期化
            Logger.Initialize();
            
            // Native Messaging Hostモードかチェック
            // Chromeから起動される場合、環境変数をチェック
            bool isNativeMessagingMode = Environment.GetCommandLineArgs().Contains("--native-messaging-host") ||
                                          IsStandardInputRedirected();
            
            if (isNativeMessagingMode)
            {
                // コンソールモード：Native Messaging Hostとして動作
                Logger.WriteInfo("Starting in Native Messaging Host mode...");
                RunNativeMessagingHost();
                return;
            }
            
            // 通常のGUIモード：コンソールウィンドウを隠す
            FreeConsole();
            
            Logger.WriteInfo("Application starting in GUI mode...");
            ApplicationConfiguration.Initialize();
            Application.Run(new MainForm());
            Logger.WriteInfo("Application closed.");
        }
        
        /// <summary>
        /// 標準入力がリダイレクトされているかチェック
        /// （Chromeから起動された場合はtrue）
        /// </summary>
        static bool IsStandardInputRedirected()
        {
            try
            {
                return Console.IsInputRedirected;
            }
            catch
            {
                return false;
            }
        }
        
        /// <summary>
        /// Native Messaging Hostモードで実行
        /// </summary>
        static void RunNativeMessagingHost()
        {
            LcdCommRevA? lcdComm = null;
            
            try
            {
                // デバイスに自動接続を試みる
                try
                {
                    var port = LcdCommRevA.AutoDetectComPort();
                    if (port != null)
                    {
                        Logger.WriteInfo($"Device detected: {port}");
                        lcdComm = new LcdCommRevA(port, 320, 480);
                        lcdComm.Initialize();
                        
                        // デフォルト設定
                        lcdComm.SetBrightness(25);
                        lcdComm.SetOrientation(Orientation.Landscape);
                        lcdComm.Clear();
                        
                        Logger.WriteInfo("Device connected and ready");
                    }
                    else
                    {
                        Logger.WriteInfo("No device detected. Email notifications will be logged only.");
                    }
                }
                catch (Exception ex)
                {
                    Logger.WriteError("Failed to connect to device", ex);
                }
                
                using var host = new NativeMessagingHost();
                
                // メール受信時の処理
                host.OnEmailReceived += (email) =>
                {
                    Logger.WriteInfo($"Email received: From={email.Sender}, Subject={email.Subject}");
                    
                    // デバイスに表示
                    if (lcdComm != null && lcdComm.IsConnected)
                    {
                        DisplayEmailOnDevice(email, lcdComm);
                    }
                };
                
                host.Start();
                
                Logger.WriteInfo("Native Messaging Host is running...");
                
                // 無限ループで待機（Chromeが切断するまで）
                while (true)
                {
                    System.Threading.Thread.Sleep(1000);
                }
            }
            catch (Exception ex)
            {
                Logger.WriteError("Native Messaging Host error", ex);
            }
            finally
            {
                lcdComm?.Dispose();
            }
        }
        
        /// <summary>
        /// デバイスにメールを表示
        /// </summary>
        static void DisplayEmailOnDevice(EmailMessage email, LcdCommRevA lcdComm)
        {
            try
            {
                // メール表示画面を作成
                using var canvas = new Bitmap(lcdComm.Width, lcdComm.Height);
                using var g = Graphics.FromImage(canvas);
                
                g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
                g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAlias;
                g.Clear(Color.Black);

                int margin = 15;
                int y = margin;

                // タイトル
                using (var titleFont = new Font("メイリオ", 24, FontStyle.Bold))
                using (var titleBrush = new SolidBrush(Color.FromArgb(255, 200, 50)))
                {
                    g.DrawString("📧 新着メール", titleFont, titleBrush, margin, y);
                    y += 40;
                }

                // 区切り線
                using (var linePen = new Pen(Color.FromArgb(100, 100, 120), 2))
                {
                    g.DrawLine(linePen, margin, y, lcdComm.Width - margin, y);
                    y += 15;
                }

                using (var labelFont = new Font("メイリオ", 14, FontStyle.Bold))
                using (var valueFont = new Font("メイリオ", 16))
                using (var snippetFont = new Font("メイリオ", 14))
                using (var labelBrush = new SolidBrush(Color.FromArgb(150, 150, 150)))
                using (var valueBrush = new SolidBrush(Color.White))
                using (var snippetBrush = new SolidBrush(Color.FromArgb(200, 200, 200)))
                {
                    // 送信者
                    g.DrawString("送信者:", labelFont, labelBrush, margin, y);
                    y += 22;
                    g.DrawString(TruncateText(email.Sender, 30), valueFont, valueBrush, margin + 10, y);
                    y += 35;

                    // 件名
                    g.DrawString("件名:", labelFont, labelBrush, margin, y);
                    y += 22;
                    
                    // 件名を折り返し表示
                    string[] subjectLines = WrapText(email.Subject, 35);
                    foreach (var line in subjectLines)
                    {
                        g.DrawString(line, valueFont, valueBrush, margin + 10, y);
                        y += 24;
                        if (y > lcdComm.Height - 100) break;
                    }
                    y += 10;

                    // 本文
                    if (!string.IsNullOrWhiteSpace(email.Snippet) && y < lcdComm.Height - 50)
                    {
                        g.DrawString("内容:", labelFont, labelBrush, margin, y);
                        y += 22;
                        
                        string[] snippetLines = WrapText(email.Snippet, 40);
                        int lineCount = 0;
                        foreach (var line in snippetLines)
                        {
                            if (y > lcdComm.Height - 30) break;
                            g.DrawString(line, snippetFont, snippetBrush, margin + 10, y);
                            y += 20;
                            lineCount++;
                            if (lineCount >= 5) break; // 最大5行
                        }
                    }
                }

                // デバイスに表示
                lcdComm.DisplayBitmap(canvas, 0, 0);
                Logger.WriteInfo("Email displayed on device");
            }
            catch (Exception ex)
            {
                Logger.WriteError("Error displaying email on device", ex);
            }
        }
        
        /// <summary>
        /// テキストを指定文字数で切り詰め
        /// </summary>
        static string TruncateText(string text, int maxLength)
        {
            if (text.Length <= maxLength) return text;
            return text.Substring(0, maxLength - 3) + "...";
        }
        
        /// <summary>
        /// テキストを指定文字数で折り返し
        /// </summary>
        static string[] WrapText(string text, int maxCharsPerLine)
        {
            var lines = new List<string>();
            var currentLine = "";
            
            foreach (char c in text)
            {
                currentLine += c;
                if (currentLine.Length >= maxCharsPerLine)
                {
                    lines.Add(currentLine);
                    currentLine = "";
                }
            }
            
            if (currentLine.Length > 0)
            {
                lines.Add(currentLine);
            }
            
            return lines.ToArray();
        }
    }
}



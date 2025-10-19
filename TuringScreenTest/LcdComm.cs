using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO.Ports;
using System.Linq;
using System.Management;
using System.Runtime.InteropServices;
using System.Threading;

namespace TuringScreenTest
{
    /// <summary>
    /// 画面の向き
    /// </summary>
    public enum Orientation
    {
        Portrait = 0,
        Landscape = 2,
        ReversePortrait = 1,
        ReverseLandscape = 3
    }

    /// <summary>
    /// LCDコマンド（Rev. A用）
    /// </summary>
    public enum Command
    {
        Reset = 101,
        Clear = 102,
        ToBlack = 103,
        ScreenOff = 108,
        ScreenOn = 109,
        SetBrightness = 110,
        SetOrientation = 121,
        DisplayBitmap = 197,
        Hello = 69
    }

    /// <summary>
    /// Turing Smart Screen (Rev. A) 通信クラス
    /// </summary>
    public class LcdCommRevA : IDisposable
    {
        private SerialPort? serialPort;
        private int displayWidth;
        private int displayHeight;
        private Orientation currentOrientation = Orientation.Portrait;

        public int Width => currentOrientation == Orientation.Portrait || currentOrientation == Orientation.ReversePortrait
            ? displayWidth : displayHeight;

        public int Height => currentOrientation == Orientation.Portrait || currentOrientation == Orientation.ReversePortrait
            ? displayHeight : displayWidth;

        public bool IsConnected => serialPort?.IsOpen ?? false;

        /// <summary>
        /// コンストラクタ
        /// </summary>
        public LcdCommRevA(string comPort, int width = 320, int height = 480)
        {
            displayWidth = width;
            displayHeight = height;
            OpenSerial(comPort);
        }

        /// <summary>
        /// 利用可能なCOMポートを取得
        /// </summary>
        public static string[] GetAvailableComPorts()
        {
            return SerialPort.GetPortNames().OrderBy(p => p).ToArray();
        }

        /// <summary>
        /// Turing Smart ScreenのCOMポートを自動検出
        /// </summary>
        public static string? AutoDetectComPort()
        {
            try
            {
                // SerialPortから候補を取得
                var ports = SerialPort.GetPortNames();
                
                foreach (var port in ports)
                {
                    try
                    {
                        // WMIでデバイス情報を取得
                        using var searcher = new ManagementObjectSearcher(
                            $"SELECT * FROM Win32_PnPEntity WHERE Name LIKE '%{port}%'");
                        
                        foreach (ManagementObject obj in searcher.Get())
                        {
                            var deviceId = obj["DeviceID"]?.ToString() ?? "";
                            
                            // VID=1A86 & PID=5722 をチェック（Turing Screen Rev. A）
                            if (deviceId.Contains("VID_1A86") && deviceId.Contains("PID_5722"))
                            {
                                return port;
                            }
                        }
                    }
                    catch { }
                }
            }
            catch { }

            return null;
        }

        /// <summary>
        /// シリアルポートを開く
        /// </summary>
        private void OpenSerial(string comPort)
        {
            try
            {
                serialPort = new SerialPort(comPort, 115200)
                {
                    ReadTimeout = 2000,
                    WriteTimeout = 5000,  // タイムアウトを延長
                    Handshake = Handshake.RequestToSend
                };
                serialPort.Open();
            }
            catch (Exception ex)
            {
                throw new Exception($"COMポート {comPort} を開けませんでした: {ex.Message}", ex);
            }
        }

        /// <summary>
        /// コマンド送信
        /// </summary>
        private void SendCommand(Command cmd, int x, int y, int ex, int ey)
        {
            if (serialPort == null || !serialPort.IsOpen)
                throw new InvalidOperationException("シリアルポートが開いていません");

            byte[] buffer = new byte[6];
            buffer[0] = (byte)(x >> 2);
            buffer[1] = (byte)(((x & 3) << 6) + (y >> 4));
            buffer[2] = (byte)(((y & 15) << 4) + (ex >> 6));
            buffer[3] = (byte)(((ex & 63) << 2) + (ey >> 8));
            buffer[4] = (byte)(ey & 255);
            buffer[5] = (byte)cmd;

            serialPort.Write(buffer, 0, buffer.Length);
        }

        /// <summary>
        /// 初期化（Hello コマンド）
        /// </summary>
        public void Initialize()
        {
            if (serialPort == null || !serialPort.IsOpen)
                throw new InvalidOperationException("シリアルポートが開いていません");

            byte[] hello = new byte[] { 69, 69, 69, 69, 69, 69 };
            serialPort.Write(hello, 0, hello.Length);
            Thread.Sleep(100);

            // レスポンスを読む（画面サイズの自動検出）
            try
            {
                byte[] response = new byte[6];
                int bytesRead = serialPort.Read(response, 0, 6);
                
                if (bytesRead == 6)
                {
                    // UsbMonitor 5" の場合
                    if (response.All(b => b == 0x02))
                    {
                        displayWidth = 480;
                        displayHeight = 800;
                    }
                    // UsbMonitor 7" の場合
                    else if (response.All(b => b == 0x03))
                    {
                        displayWidth = 600;
                        displayHeight = 1024;
                    }
                }
            }
            catch { }

            serialPort.DiscardInBuffer();
        }

        /// <summary>
        /// 画面をリセット
        /// </summary>
        public void Reset()
        {
            SendCommand(Command.Reset, 0, 0, 0, 0);
            Thread.Sleep(5000); // リセット待ち
        }

        /// <summary>
        /// 画面をクリア
        /// </summary>
        public void Clear()
        {
            try
            {
                var savedOrientation = currentOrientation;
                SetOrientation(Orientation.Portrait); // バグ回避：クリア前はPortraitにする
                SendCommand(Command.Clear, 0, 0, 0, 0);
                Thread.Sleep(100);
                SetOrientation(savedOrientation);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Clear error: {ex.Message}");
                throw;
            }
        }

        /// <summary>
        /// 輝度設定（0-100%）
        /// </summary>
        public void SetBrightness(int level)
        {
            if (level < 0 || level > 100)
                throw new ArgumentException("輝度は0-100の範囲で指定してください");

            int levelAbsolute = 255 - (int)((level / 100.0) * 255);
            SendCommand(Command.SetBrightness, levelAbsolute, 0, 0, 0);
        }

        /// <summary>
        /// 画面の向きを設定
        /// </summary>
        public void SetOrientation(Orientation orientation)
        {
            currentOrientation = orientation;
            int width = Width;
            int height = Height;

            byte[] buffer = new byte[16];
            buffer[0] = 0;
            buffer[1] = 0;
            buffer[2] = 0;
            buffer[3] = 0;
            buffer[4] = 0;
            buffer[5] = (byte)Command.SetOrientation;
            buffer[6] = (byte)((int)orientation + 100);
            buffer[7] = (byte)(width >> 8);
            buffer[8] = (byte)(width & 255);
            buffer[9] = (byte)(height >> 8);
            buffer[10] = (byte)(height & 255);

            if (serialPort != null && serialPort.IsOpen)
            {
                serialPort.Write(buffer, 0, buffer.Length);
            }
        }

        /// <summary>
        /// テキストを表示
        /// </summary>
        public void DisplayText(string text, int x, int y, Font font, Color fontColor, Color backgroundColor)
        {
            // テキストサイズを計測
            using var measureBitmap = new Bitmap(1, 1);
            using var measureGraphics = Graphics.FromImage(measureBitmap);
            var textSize = measureGraphics.MeasureString(text, font);

            int width = (int)Math.Ceiling(textSize.Width) + 4;
            int height = (int)Math.Ceiling(textSize.Height) + 4;

            // テキスト画像を生成
            using var bitmap = new Bitmap(width, height, PixelFormat.Format24bppRgb);
            using var graphics = Graphics.FromImage(bitmap);
            
            graphics.Clear(backgroundColor);
            graphics.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAlias;
            using var brush = new SolidBrush(fontColor);
            graphics.DrawString(text, font, brush, 2, 2);

            // 画像を表示
            DisplayBitmap(bitmap, x, y);
        }

        /// <summary>
        /// ビットマップを表示
        /// </summary>
        public void DisplayBitmap(Bitmap bitmap, int x, int y)
        {
            if (serialPort == null || !serialPort.IsOpen)
                throw new InvalidOperationException("シリアルポートが開いていません");

            int imageWidth = bitmap.Width;
            int imageHeight = bitmap.Height;

            // ⚠️ 重要：負の座標や画面外の座標を処理
            // 完全に画面外の場合は何もしない
            if (x >= Width || y >= Height || x + imageWidth <= 0 || y + imageHeight <= 0)
                return;

            // 画面外にはみ出る部分を計算
            int srcX = 0;
            int srcY = 0;
            int displayX = x;
            int displayY = y;
            int displayWidth = imageWidth;
            int displayHeight = imageHeight;

            // 左にはみ出る場合
            if (x < 0)
            {
                srcX = -x;  // ビットマップの開始位置をずらす
                displayWidth += x;  // 表示幅を減らす
                displayX = 0;  // 表示開始位置は0
            }

            // 上にはみ出る場合
            if (y < 0)
            {
                srcY = -y;
                displayHeight += y;
                displayY = 0;
            }

            // 右にはみ出る場合
            if (displayX + displayWidth > Width)
            {
                displayWidth = Width - displayX;
            }

            // 下にはみ出る場合
            if (displayY + displayHeight > Height)
            {
                displayHeight = Height - displayY;
            }

            // 最終チェック：表示領域が有効か
            if (displayWidth <= 0 || displayHeight <= 0)
                return;

            // はみ出る部分をクロップした新しいビットマップを作成
            Bitmap croppedBitmap = bitmap;
            if (srcX > 0 || srcY > 0 || displayWidth != imageWidth || displayHeight != imageHeight)
            {
                try
                {
                    Rectangle cropRect = new Rectangle(srcX, srcY, displayWidth, displayHeight);
                    croppedBitmap = bitmap.Clone(cropRect, bitmap.PixelFormat);
                }
                catch
                {
                    // クロップに失敗した場合は何もしない
                    return;
                }
            }

            try
            {
                // 領域を指定（画面内の座標のみ）
                int x1 = displayX + displayWidth - 1;
                int y1 = displayY + displayHeight - 1;

                // ビットマップをRGB565に変換
                byte[] rgb565Data = ConvertToRGB565(croppedBitmap, displayWidth, displayHeight);

                // コマンド送信（必ず0以上の座標）
                SendCommand(Command.DisplayBitmap, displayX, displayY, x1, y1);

                // 画像データを送信（チャンク分割）
                // チャンクサイズを小さくして安定性を向上
                int chunkSize = Width * 4;  // 8→4に変更
                int totalChunks = (rgb565Data.Length + chunkSize - 1) / chunkSize;
                
                for (int i = 0; i < rgb565Data.Length; i += chunkSize)
                {
                    int size = Math.Min(chunkSize, rgb565Data.Length - i);
                    
                    try
                    {
                        serialPort.Write(rgb565Data, i, size);
                        Thread.Sleep(2); // 送信速度調整（1ms→2ms）
                    }
                    catch (TimeoutException)
                    {
                        // タイムアウトエラーをログに記録
                        System.Diagnostics.Debug.WriteLine($"DisplayBitmap: Timeout at chunk {i / chunkSize + 1}/{totalChunks}");
                        throw;
                    }
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"DisplayBitmap error at ({displayX}, {displayY}), size ({displayWidth}x{displayHeight}): {ex.Message}");
                throw;
            }
            finally
            {
                // クロップしたビットマップを破棄
                if (croppedBitmap != bitmap)
                {
                    croppedBitmap.Dispose();
                }
            }
        }

        /// <summary>
        /// BitmapをRGB565リトルエンディアン形式に変換
        /// </summary>
        private byte[] ConvertToRGB565(Bitmap bitmap, int width, int height)
        {
            byte[] result = new byte[width * height * 2];
            int index = 0;

            BitmapData? bmpData = null;
            try
            {
                bmpData = bitmap.LockBits(
                    new Rectangle(0, 0, width, height),
                    ImageLockMode.ReadOnly,
                    PixelFormat.Format24bppRgb);

                unsafe
                {
                    byte* ptr = (byte*)bmpData.Scan0;
                    int stride = bmpData.Stride;

                    for (int y = 0; y < height; y++)
                    {
                        for (int x = 0; x < width; x++)
                        {
                            int offset = y * stride + x * 3;
                            byte b = ptr[offset];
                            byte g = ptr[offset + 1];
                            byte r = ptr[offset + 2];

                            // RGB565に変換
                            ushort rgb565 = (ushort)(
                                ((r >> 3) << 11) |
                                ((g >> 2) << 5) |
                                (b >> 3)
                            );

                            // リトルエンディアンで格納
                            result[index++] = (byte)(rgb565 & 0xFF);
                            result[index++] = (byte)(rgb565 >> 8);
                        }
                    }
                }
            }
            finally
            {
                if (bmpData != null)
                    bitmap.UnlockBits(bmpData);
            }

            return result;
        }

        public void Dispose()
        {
            serialPort?.Close();
            serialPort?.Dispose();
        }
    }
}


using System;
using System.IO;

namespace TuringScreenTest
{
    /// <summary>
    /// ログ出力クラス
    /// </summary>
    public static class Logger
    {
        private static string logDirectory = "";
        private static string logFilePath = "";
        private static readonly object lockObj = new object();

        /// <summary>
        /// ログの初期化
        /// </summary>
        public static void Initialize()
        {
            try
            {
                // exeと同じフォルダーにlogフォルダーを作成
                string exePath = AppDomain.CurrentDomain.BaseDirectory;
                logDirectory = Path.Combine(exePath, "log");
                
                if (!Directory.Exists(logDirectory))
                {
                    Directory.CreateDirectory(logDirectory);
                }

                // ログファイル名（日時付き）
                string timestamp = DateTime.Now.ToString("yyyyMMdd_HHmmss");
                logFilePath = Path.Combine(logDirectory, $"TuringScreen_{timestamp}.log");

                // 初期メッセージ
                WriteLog("========================================");
                WriteLog("Turing Smart Screen Test Tool");
                WriteLog($"Started at: {DateTime.Now:yyyy/MM/dd HH:mm:ss}");
                WriteLog("========================================");
            }
            catch (Exception ex)
            {
                // ログ初期化に失敗してもアプリは動作させる
                System.Diagnostics.Debug.WriteLine($"Logger initialization failed: {ex.Message}");
            }
        }

        /// <summary>
        /// ログを書き込む
        /// </summary>
        public static void WriteLog(string message)
        {
            if (string.IsNullOrEmpty(logFilePath))
                return;

            try
            {
                lock (lockObj)
                {
                    string logMessage = $"[{DateTime.Now:yyyy/MM/dd HH:mm:ss.fff}] {message}";
                    File.AppendAllText(logFilePath, logMessage + Environment.NewLine);
                    
                    // デバッグウィンドウにも出力
                    System.Diagnostics.Debug.WriteLine(logMessage);
                }
            }
            catch
            {
                // ログ書き込み失敗は無視
            }
        }

        /// <summary>
        /// エラーログを書き込む
        /// </summary>
        public static void WriteError(string message, Exception? ex = null)
        {
            string errorMessage = $"ERROR: {message}";
            if (ex != null)
            {
                errorMessage += $" - {ex.Message}";
                errorMessage += Environment.NewLine + ex.StackTrace;
            }
            WriteLog(errorMessage);
        }

        /// <summary>
        /// 情報ログを書き込む
        /// </summary>
        public static void WriteInfo(string message)
        {
            WriteLog($"INFO: {message}");
        }

        /// <summary>
        /// デバッグログを書き込む
        /// </summary>
        public static void WriteDebug(string message)
        {
            WriteLog($"DEBUG: {message}");
        }
    }
}



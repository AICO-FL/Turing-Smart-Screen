using System;
using System.IO;
using System.Text.Json;

namespace TuringScreenTest
{
    /// <summary>
    /// アプリケーション設定
    /// </summary>
    public class AppSettings
    {
        public string LastComPort { get; set; } = "";
        public int Brightness { get; set; } = 25;
        public int Orientation { get; set; } = 1;  // 0=縦, 1=横, 2=縦反転, 3=横反転
        public bool AutoConnectOnStartup { get; set; } = true;
        public string LogoImagePath { get; set; } = "";  // 起動時ロゴ画像のパス

        private static readonly string SettingsFilePath = 
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), 
                         "TuringScreenTest", "settings.json");

        /// <summary>
        /// 設定を読み込む
        /// </summary>
        public static AppSettings Load()
        {
            try
            {
                if (File.Exists(SettingsFilePath))
                {
                    string json = File.ReadAllText(SettingsFilePath);
                    var settings = JsonSerializer.Deserialize<AppSettings>(json);
                    return settings ?? new AppSettings();
                }
            }
            catch
            {
                // エラー時はデフォルト設定を返す
            }

            return new AppSettings();
        }

        /// <summary>
        /// 設定を保存する
        /// </summary>
        public void Save()
        {
            try
            {
                // ディレクトリが存在しない場合は作成
                string? directory = Path.GetDirectoryName(SettingsFilePath);
                if (directory != null && !Directory.Exists(directory))
                {
                    Directory.CreateDirectory(directory);
                }

                // JSON形式で保存
                var options = new JsonSerializerOptions { WriteIndented = true };
                string json = JsonSerializer.Serialize(this, options);
                File.WriteAllText(SettingsFilePath, json);
            }
            catch
            {
                // エラーは無視（設定保存は必須ではない）
            }
        }
    }
}



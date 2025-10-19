using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Text.Json;
using System.Threading.Tasks;

namespace TuringScreenTest
{
    /// <summary>
    /// ビットコイン価格モニター
    /// </summary>
    public class BitcoinMonitor : IDisposable
    {
        private static readonly HttpClient httpClient = new HttpClient();
        private List<BitcoinPrice> priceHistory = new List<BitcoinPrice>();
        
        // 時間足ごとにデータを個別に保存
        private Dictionary<TimeFrame, List<OhlcData>> ohlcDataByTimeFrame = new Dictionary<TimeFrame, List<OhlcData>>();
        
        private const int MaxHistoryCount = 60; // 最大60データポイント保持

        public class BitcoinPrice
        {
            public DateTime Timestamp { get; set; }
            public decimal PriceUsd { get; set; }
            public decimal PriceJpy { get; set; }
            public decimal Change24h { get; set; }
        }

        public class OhlcData
        {
            public DateTime Timestamp { get; set; }
            public decimal Open { get; set; }    // 始値
            public decimal High { get; set; }    // 高値
            public decimal Low { get; set; }     // 安値
            public decimal Close { get; set; }   // 終値
        }

        public enum TimeFrame
        {
            ThirtyMinutes,  // 30分足（CoinGeckoで取得可能）
            OneHour,        // 1時間足
            FourHours,      // 4時間足
            OneDay,         // 日足
            OneWeek         // 週足
        }

        public List<BitcoinPrice> PriceHistory => priceHistory;
        public BitcoinPrice? LatestPrice => priceHistory.LastOrDefault();
        public TimeFrame CurrentTimeFrame { get; set; } = TimeFrame.OneHour;

        public List<OhlcData> GetOhlcForTimeFrame(TimeFrame timeFrame)
        {
            if (ohlcDataByTimeFrame.ContainsKey(timeFrame))
            {
                return ohlcDataByTimeFrame[timeFrame];
            }
            return new List<OhlcData>();
        }

        static BitcoinMonitor()
        {
            httpClient.Timeout = TimeSpan.FromSeconds(10);
        }

        /// <summary>
        /// CoinGecko APIから現在のビットコイン価格を取得
        /// </summary>
        public async Task<BitcoinPrice?> FetchCurrentPriceAsync()
        {
            try
            {
                // CoinGecko API（無料、認証不要）
                string url = "https://api.coingecko.com/api/v3/simple/price?ids=bitcoin&vs_currencies=usd,jpy&include_24hr_change=true";
                
                var response = await httpClient.GetStringAsync(url);
                using var doc = JsonDocument.Parse(response);
                
                var bitcoin = doc.RootElement.GetProperty("bitcoin");
                decimal priceUsd = bitcoin.GetProperty("usd").GetDecimal();
                decimal priceJpy = bitcoin.GetProperty("jpy").GetDecimal();
                decimal change24h = bitcoin.GetProperty("usd_24h_change").GetDecimal();

                var price = new BitcoinPrice
                {
                    Timestamp = DateTime.Now,
                    PriceUsd = priceUsd,
                    PriceJpy = priceJpy,
                    Change24h = change24h
                };

                // 履歴に追加
                priceHistory.Add(price);
                
                // 古いデータを削除（最大60件まで保持）
                if (priceHistory.Count > MaxHistoryCount)
                {
                    priceHistory.RemoveAt(0);
                }

                return price;
            }
            catch (Exception ex)
            {
                // エラー時はnullを返す
                System.Diagnostics.Debug.WriteLine($"Bitcoin price fetch error: {ex.Message}");
                return null;
            }
        }

        /// <summary>
        /// CoinGecko APIからOHLCデータを取得（ローソク足用）
        /// </summary>
        public async Task<bool> FetchOhlcDataAsync(TimeFrame timeFrame)
        {
            try
            {
                CurrentTimeFrame = timeFrame;
                
                // 時間足に応じてdaysパラメータを設定
                // CoinGecko OHLC APIは daysパラメータで自動的に粒度が変わる:
                // days=1: 30分足, days=2-7: 1時間足, days=8-30: 4時間足,
                // days=31-90: 4時間足, days=91-180: 日足, days=181-: 週足
                int days = timeFrame switch
                {
                    TimeFrame.ThirtyMinutes => 1,   // 30分足: 1日分（48本）
                    TimeFrame.OneHour => 7,         // 1時間足: 7日分（168本）
                    TimeFrame.FourHours => 30,      // 4時間足: 30日分（180本）
                    TimeFrame.OneDay => 90,         // 日足: 90日分（90本）
                    TimeFrame.OneWeek => 365,       // 週足: 1年分（52本）
                    _ => 1
                };

                // CoinGecko OHLC API
                string url = $"https://api.coingecko.com/api/v3/coins/bitcoin/ohlc?vs_currency=usd&days={days}";
                
                var response = await httpClient.GetStringAsync(url);
                using var doc = JsonDocument.Parse(response);
                
                // 時間足ごとに個別のリストに保存
                var dataList = new List<OhlcData>();
                
                foreach (var element in doc.RootElement.EnumerateArray())
                {
                    // データ形式: [timestamp, open, high, low, close]
                    long timestamp = element[0].GetInt64();
                    decimal open = element[1].GetDecimal();
                    decimal high = element[2].GetDecimal();
                    decimal low = element[3].GetDecimal();
                    decimal close = element[4].GetDecimal();

                    var ohlc = new OhlcData
                    {
                        Timestamp = DateTimeOffset.FromUnixTimeMilliseconds(timestamp).LocalDateTime,
                        Open = open,
                        High = high,
                        Low = low,
                        Close = close
                    };

                    dataList.Add(ohlc);
                }

                // 時間足ごとのディクショナリに保存
                ohlcDataByTimeFrame[timeFrame] = dataList;

                return dataList.Count > 0;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"OHLC fetch error: {ex.Message}");
                return false;
            }
        }

        /// <summary>
        /// 時間足の名称を取得
        /// </summary>
        public static string GetTimeFrameName(TimeFrame timeFrame)
        {
            return timeFrame switch
            {
                TimeFrame.ThirtyMinutes => "30分足",
                TimeFrame.OneHour => "1時間足",
                TimeFrame.FourHours => "4時間足",
                TimeFrame.OneDay => "日足",
                TimeFrame.OneWeek => "週足",
                _ => "不明"
            };
        }

        /// <summary>
        /// 価格履歴をクリア
        /// </summary>
        public void ClearHistory()
        {
            priceHistory.Clear();
            ohlcDataByTimeFrame.Clear();
        }

        /// <summary>
        /// 現在の時間足のOHLCデータを取得
        /// </summary>
        public List<OhlcData> GetCurrentOhlcData(int count = 30)
        {
            var data = GetOhlcForTimeFrame(CurrentTimeFrame);
            if (data.Count == 0)
                return new List<OhlcData>();

            // 表示する本数を時間足によって調整
            int displayCount = CurrentTimeFrame switch
            {
                TimeFrame.ThirtyMinutes => Math.Min(30, count),  // 30分足: 30本（15時間分）
                TimeFrame.OneHour => Math.Min(24, count),        // 1時間足: 24本（1日分）
                TimeFrame.FourHours => Math.Min(30, count),      // 4時間足: 30本（5日分）
                TimeFrame.OneDay => Math.Min(30, count),         // 日足: 30本（1ヶ月分）
                TimeFrame.OneWeek => Math.Min(20, count),        // 週足: 20本（5ヶ月分）
                _ => count
            };

            // 最新のN件を取得
            return data.TakeLast(displayCount).ToList();
        }

        public void Dispose()
        {
            // HttpClientは静的なので破棄しない
        }
    }
}


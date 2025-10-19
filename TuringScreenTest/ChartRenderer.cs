using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;

namespace TuringScreenTest
{
    /// <summary>
    /// チャート描画クラス
    /// </summary>
    public static class ChartRenderer
    {
        /// <summary>
        /// ローソク足チャートを描画
        /// </summary>
        public static Bitmap DrawCandlestickChart(
            List<BitcoinMonitor.OhlcData> ohlcData,
            int width,
            int height,
            Color upColor,        // 陽線（上昇）の色
            Color downColor,      // 陰線（下降）の色
            Color backgroundColor,
            Color gridColor,
            bool showGrid = true,
            bool showMA = true,   // 移動平均線を表示
            string timeFrameName = "")
        {
            var bitmap = new Bitmap(width, height);
            using var g = Graphics.FromImage(bitmap);
            
            g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
            g.Clear(backgroundColor);

            if (ohlcData.Count < 1)
            {
                // データが不足している場合はメッセージを表示
                using var font = new Font("メイリオ", 12);
                g.DrawString("データ取得中...", font, Brushes.Gray, 10, height / 2 - 10);
                return bitmap;
            }

            // 価格範囲を計算
            decimal minPrice = ohlcData.Min(d => d.Low);
            decimal maxPrice = ohlcData.Max(d => d.High);
            decimal range = maxPrice - minPrice;
            
            if (range == 0) range = 1; // ゼロ除算を防ぐ
            
            // スケールに余裕を持たせる（5%）
            decimal padding = range * 0.05m;
            minPrice -= padding;
            maxPrice += padding;
            range = maxPrice - minPrice;

            // グリッドを描画
            if (showGrid)
            {
                using var gridPen = new Pen(gridColor, 1);
                gridPen.DashStyle = System.Drawing.Drawing2D.DashStyle.Dot;

                // 横線（5本）
                for (int i = 0; i <= 4; i++)
                {
                    int y = height * i / 4;
                    g.DrawLine(gridPen, 0, y, width, y);
                }

                // 縦線
                int verticalLines = Math.Min(ohlcData.Count, 6);
                for (int i = 0; i <= verticalLines; i++)
                {
                    int x = width * i / verticalLines;
                    g.DrawLine(gridPen, x, 0, x, height);
                }
            }

            // ローソク足の幅を計算
            float candleWidth = (float)width / ohlcData.Count * 0.7f;  // 70%を実体に使用
            float spacing = (float)width / ohlcData.Count;

            // ローソク足を描画
            for (int i = 0; i < ohlcData.Count; i++)
            {
                var candle = ohlcData[i];
                float centerX = (i + 0.5f) * spacing;

                // 陽線（上昇）か陰線（下降）か判定
                bool isUp = candle.Close >= candle.Open;
                Color candleColor = isUp ? upColor : downColor;

                // 価格をY座標に変換（上下反転）
                float highY = height - (float)((candle.High - minPrice) / range * height);
                float lowY = height - (float)((candle.Low - minPrice) / range * height);
                float openY = height - (float)((candle.Open - minPrice) / range * height);
                float closeY = height - (float)((candle.Close - minPrice) / range * height);

                // ヒゲ（高値〜安値の線）を描画
                using var wickPen = new Pen(candleColor, 1);
                g.DrawLine(wickPen, centerX, highY, centerX, lowY);

                // 実体（始値〜終値の矩形）を描画
                float bodyTop = Math.Min(openY, closeY);
                float bodyHeight = Math.Abs(closeY - openY);
                
                // 実体の高さが0の場合（始値=終値）は最小1pxにする
                if (bodyHeight < 1) bodyHeight = 1;

                float bodyLeft = centerX - candleWidth / 2;

                if (isUp)
                {
                    // 陽線: 塗りつぶし（または枠のみ）
                    using var bodyBrush = new SolidBrush(candleColor);
                    g.FillRectangle(bodyBrush, bodyLeft, bodyTop, candleWidth, bodyHeight);
                }
                else
                {
                    // 陰線: 塗りつぶし
                    using var bodyBrush = new SolidBrush(candleColor);
                    g.FillRectangle(bodyBrush, bodyLeft, bodyTop, candleWidth, bodyHeight);
                }

                // 枠線を描画
                using var borderPen = new Pen(candleColor, 1);
                g.DrawRectangle(borderPen, bodyLeft, bodyTop, candleWidth, bodyHeight);
            }

            // 移動平均線を描画
            if (showMA && ohlcData.Count >= 5)
            {
                try
                {
                    // MA5（5期間移動平均）
                    DrawMovingAverageLine(g, ohlcData, 5, spacing, minPrice, range, height, Color.Cyan, width);

                    // MA20（20期間移動平均）
                    if (ohlcData.Count >= 20)
                    {
                        DrawMovingAverageLine(g, ohlcData, 20, spacing, minPrice, range, height, Color.Magenta, width);
                    }
                }
                catch (Exception ex)
                {
                    // MA描画エラーは無視（チャート本体は表示）
                    System.Diagnostics.Debug.WriteLine($"MA drawing error: {ex.Message}");
                }
            }

            // 価格ラベルを描画
            using var labelFont = new Font("Consolas", 8, FontStyle.Bold);
            using var labelBrush = new SolidBrush(Color.White);
            using var labelBg = new SolidBrush(Color.FromArgb(200, 0, 0, 0));
            
            // 最高値
            string maxLabel = $"${maxPrice:N0}";
            var maxSize = g.MeasureString(maxLabel, labelFont);
            g.FillRectangle(labelBg, 2, 2, maxSize.Width + 2, maxSize.Height);
            g.DrawString(maxLabel, labelFont, labelBrush, 3, 2);
            
            // 最安値
            string minLabel = $"${minPrice:N0}";
            var minSize = g.MeasureString(minLabel, labelFont);
            g.FillRectangle(labelBg, 2, height - minSize.Height - 2, minSize.Width + 2, minSize.Height);
            g.DrawString(minLabel, labelFont, labelBrush, 3, height - minSize.Height - 2);

            // 最新の終値
            if (ohlcData.Count > 0)
            {
                var latest = ohlcData.Last();
                string currentLabel = $"${latest.Close:N0}";
                var currentSize = g.MeasureString(currentLabel, labelFont);
                float currentY = height - (float)((latest.Close - minPrice) / range * height);
                
                // 背景付きラベル
                g.FillRectangle(labelBg, width - currentSize.Width - 4, currentY - currentSize.Height / 2, 
                    currentSize.Width + 2, currentSize.Height);
                g.DrawString(currentLabel, labelFont, labelBrush, width - currentSize.Width - 3, 
                    currentY - currentSize.Height / 2);
            }

            // BTC/USDタイトルは表示しない（上部ヘッダーに既にあるため）

            // 時間足を中央上部に大きく表示
            if (!string.IsNullOrEmpty(timeFrameName))
            {
                using var timeFrameFont = new Font("メイリオ", 18, FontStyle.Bold);
                using var timeFrameBrush = new SolidBrush(Color.Yellow);
                using var timeFrameBg = new SolidBrush(Color.FromArgb(230, 0, 0, 0));
                
                var tfSize = g.MeasureString(timeFrameName, timeFrameFont);
                float tfX = (width - tfSize.Width) / 2;  // 中央揃え
                g.FillRectangle(timeFrameBg, tfX - 5, 5, tfSize.Width + 10, tfSize.Height + 8);
                g.DrawString(timeFrameName, timeFrameFont, timeFrameBrush, tfX, 7);
            }
            
            // MA情報を右下にさりげなく表示
            if (showMA)
            {
                using var maFont = new Font("Consolas", 9);  // 小さく、さりげなく
                using var ma5Brush = new SolidBrush(Color.Cyan);
                using var ma20Brush = new SolidBrush(Color.Magenta);
                using var maBg = new SolidBrush(Color.FromArgb(150, 0, 0, 0));  // より透明に
                
                string maText = ohlcData.Count >= 20 ? "MA5 / MA20" : "MA5";
                var maSize = g.MeasureString(maText, maFont);
                
                // 右下に配置
                int maX = width - (int)maSize.Width - 15;
                int maY = height - (int)maSize.Height - 8;
                
                g.FillRectangle(maBg, maX - 3, maY - 2, maSize.Width + 6, maSize.Height + 4);
                
                if (ohlcData.Count >= 20)
                {
                    // MA5部分をシアンで
                    g.DrawString("MA5", maFont, ma5Brush, maX, maY);
                    var ma5Width = g.MeasureString("MA5", maFont).Width;
                    g.DrawString(" / ", maFont, new SolidBrush(Color.Gray), maX + ma5Width, maY);
                    var slashWidth = g.MeasureString(" / ", maFont).Width;
                    // MA20部分をマゼンタで
                    g.DrawString("MA20", maFont, ma20Brush, maX + ma5Width + slashWidth, maY);
                }
                else
                {
                    g.DrawString("MA5", maFont, ma5Brush, maX, maY);
                }
            }

            return bitmap;
        }

        /// <summary>
        /// 移動平均線を描画（線を1本ずつ描画して途切れを防ぐ）
        /// </summary>
        private static void DrawMovingAverageLine(
            Graphics g,
            List<BitcoinMonitor.OhlcData> ohlcData,
            int period,
            float spacing,
            decimal minPrice,
            decimal range,
            int height,
            Color lineColor,
            int width = 1000)
        {
            if (range == 0) range = 1; // ゼロ除算を防ぐ
            if (ohlcData.Count < period) return;

            using var pen = new Pen(lineColor, 2);
            pen.LineJoin = System.Drawing.Drawing2D.LineJoin.Round;

            PointF? prevPoint = null;

            for (int i = period - 1; i < ohlcData.Count; i++)
            {
                // period期間の平均を計算
                decimal sum = 0;
                int count = 0;
                
                for (int j = i - period + 1; j <= i; j++)
                {
                    if (j >= 0 && j < ohlcData.Count)
                    {
                        sum += ohlcData[j].Close;
                        count++;
                    }
                }
                
                if (count == 0) continue;
                
                decimal ma = sum / count;

                // 座標に変換
                float x = (i + 0.5f) * spacing;
                float normalizedY = (float)((ma - minPrice) / range);
                
                // Y座標を0〜1の範囲に制限
                normalizedY = Math.Max(0, Math.Min(1, normalizedY));
                float y = height - (normalizedY * height);

                // NaNやInfinityをチェック
                if (float.IsNaN(y) || float.IsInfinity(y) || 
                    float.IsNaN(x) || float.IsInfinity(x))
                {
                    prevPoint = null; // 無効なポイントの後は線を切る
                    continue;
                }

                // 範囲チェック（余裕を持たせる）
                if (y < -100 || y > height + 100 || x < -100 || x > width + 100)
                {
                    // 大きく範囲外の場合のみスキップ
                    prevPoint = null;
                    continue;
                }

                // Y座標をクランプ（描画範囲内に収める）
                float clampedY = Math.Max(-10, Math.Min(height + 10, y));
                PointF currentPoint = new PointF(x, clampedY);

                // 前のポイントがあれば線を描画
                if (prevPoint.HasValue)
                {
                    try
                    {
                        g.DrawLine(pen, prevPoint.Value, currentPoint);
                    }
                    catch
                    {
                        // 描画エラーは無視
                    }
                }

                prevPoint = currentPoint;
            }
        }

        /// <summary>
        /// 折れ線グラフを描画
        /// </summary>
        public static Bitmap DrawLineChart(
            List<decimal> values,
            int width,
            int height,
            Color lineColor,
            Color backgroundColor,
            Color gridColor,
            bool showGrid = true,
            bool autoScale = true)
        {
            var bitmap = new Bitmap(width, height);
            using var g = Graphics.FromImage(bitmap);
            
            g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
            g.Clear(backgroundColor);

            if (values.Count < 2)
            {
                // データが不足している場合はメッセージを表示
                using var font = new Font("メイリオ", 12);
                g.DrawString("データ取得中...", font, Brushes.Gray, 10, height / 2 - 10);
                return bitmap;
            }

            // 最大値・最小値を取得
            decimal minValue = values.Min();
            decimal maxValue = values.Max();
            
            // スケールに余裕を持たせる
            decimal range = maxValue - minValue;
            if (range == 0) range = 1; // ゼロ除算を防ぐ
            
            decimal padding = range * 0.1m; // 10%の余裕
            minValue -= padding;
            maxValue += padding;

            // グリッドを描画
            if (showGrid)
            {
                using var gridPen = new Pen(gridColor, 1);
                gridPen.DashStyle = System.Drawing.Drawing2D.DashStyle.Dot;

                // 横線（5本）
                for (int i = 0; i <= 4; i++)
                {
                    int y = height * i / 4;
                    g.DrawLine(gridPen, 0, y, width, y);
                }

                // 縦線（6本）
                for (int i = 0; i <= 5; i++)
                {
                    int x = width * i / 5;
                    g.DrawLine(gridPen, x, 0, x, height);
                }
            }

            // データポイントを計算
            var points = new List<PointF>();
            float stepX = (float)width / (values.Count - 1);

            for (int i = 0; i < values.Count; i++)
            {
                float x = i * stepX;
                
                // Y座標を計算（上下反転：画面座標系）
                float normalizedY = (float)((values[i] - minValue) / (maxValue - minValue));
                float y = height - (normalizedY * height);
                
                points.Add(new PointF(x, y));
            }

            // 折れ線を描画
            if (points.Count >= 2)
            {
                using var linePen = new Pen(lineColor, 2);
                g.DrawLines(linePen, points.ToArray());

                // データポイントに小さい円を描画
                using var pointBrush = new SolidBrush(lineColor);
                foreach (var point in points)
                {
                    g.FillEllipse(pointBrush, point.X - 2, point.Y - 2, 4, 4);
                }
            }

            // 最大値・最小値のラベルを描画
            using var labelFont = new Font("Consolas", 8);
            using var labelBrush = new SolidBrush(Color.White);
            
            g.DrawString($"${maxValue:N0}", labelFont, labelBrush, 2, 2);
            g.DrawString($"${minValue:N0}", labelFont, labelBrush, 2, height - 15);

            return bitmap;
        }

        /// <summary>
        /// 価格表示用のテキストビットマップを作成（コンパクト版、2行、1.5倍サイズ）
        /// </summary>
        public static Bitmap CreateCompactPriceDisplay(
            decimal priceUsd,
            decimal priceJpy,
            decimal change24h,
            Color backgroundColor)
        {
            // コンパクトサイズ（2行、1.5倍）
            int width = 300;
            int height = 55;
            
            var bitmap = new Bitmap(width, height);
            using var g = Graphics.FromImage(bitmap);
            
            g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
            g.Clear(backgroundColor);

            // 価格の色（上昇=緑、下降=赤）
            Color changeColor = change24h >= 0 ? Color.LimeGreen : Color.Red;
            string changeSymbol = change24h >= 0 ? "▲" : "▼";

            // 1行目: USD価格 + 変化率（少し大きく）
            using var priceFont = new Font("Consolas", 28, FontStyle.Bold);  // 24 → 28
            using var priceBrush = new SolidBrush(Color.Yellow);
            g.DrawString($"${priceUsd:N0}", priceFont, priceBrush, 5, 0);
            
            // 変化率（USD価格の右に）
            var usdSize = g.MeasureString($"${priceUsd:N0}", priceFont);
            using var changeFont = new Font("メイリオ", 18, FontStyle.Bold);  // 16 → 18
            using var changeBrush = new SolidBrush(changeColor);
            g.DrawString($"{changeSymbol}{Math.Abs(change24h):F1}%", changeFont, changeBrush, 
                         usdSize.Width + 10, 2);

            // 2行目: JPY価格
            using var jpyFont = new Font("メイリオ", 18);  // 16 → 18
            using var jpyBrush = new SolidBrush(Color.White);
            g.DrawString($"¥{priceJpy:N0}", jpyFont, jpyBrush, 5, 32);

            return bitmap;
        }
    }
}


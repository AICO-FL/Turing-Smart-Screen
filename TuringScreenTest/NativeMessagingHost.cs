using System;
using System.IO;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace TuringScreenTest
{
    /// <summary>
    /// Chrome Native Messaging Hostクラス
    /// Chromeプラグインとの通信を処理
    /// </summary>
    public class NativeMessagingHost : IDisposable
    {
        private Thread? listenerThread;
        private bool isRunning = false;
        private readonly Stream inputStream;
        private readonly Stream outputStream;

        public event Action<EmailMessage>? OnEmailReceived;

        public NativeMessagingHost()
        {
            // 標準入出力を使用（Chromeとの通信用）
            inputStream = Console.OpenStandardInput();
            outputStream = Console.OpenStandardOutput();
        }

        /// <summary>
        /// リスニングを開始
        /// </summary>
        public void Start()
        {
            if (isRunning) return;

            isRunning = true;
            listenerThread = new Thread(ListenForMessages)
            {
                IsBackground = true,
                Name = "NativeMessagingListener"
            };
            listenerThread.Start();

            Logger.WriteInfo("Native Messaging Host started");
        }

        /// <summary>
        /// リスニングを停止
        /// </summary>
        public void Stop()
        {
            isRunning = false;
            listenerThread?.Join(1000);
            Logger.WriteInfo("Native Messaging Host stopped");
        }

        /// <summary>
        /// Chromeからのメッセージを待機
        /// </summary>
        private void ListenForMessages()
        {
            try
            {
                while (isRunning)
                {
                    // メッセージ長を読み取り（4バイト、リトルエンディアン）
                    byte[] lengthBytes = new byte[4];
                    int bytesRead = inputStream.Read(lengthBytes, 0, 4);
                    
                    if (bytesRead == 0)
                    {
                        // 入力ストリームが閉じられた
                        break;
                    }

                    if (bytesRead != 4)
                    {
                        Logger.WriteError("Failed to read message length");
                        continue;
                    }

                    int messageLength = BitConverter.ToInt32(lengthBytes, 0);
                    
                    if (messageLength <= 0 || messageLength > 1024 * 1024) // 最大1MB
                    {
                        Logger.WriteError($"Invalid message length: {messageLength}");
                        continue;
                    }

                    // メッセージ本体を読み取り
                    byte[] messageBytes = new byte[messageLength];
                    int totalRead = 0;
                    
                    while (totalRead < messageLength)
                    {
                        int read = inputStream.Read(messageBytes, totalRead, messageLength - totalRead);
                        if (read == 0) break;
                        totalRead += read;
                    }

                    if (totalRead != messageLength)
                    {
                        Logger.WriteError($"Incomplete message received: {totalRead}/{messageLength}");
                        continue;
                    }

                    // JSONをデコード
                    string messageJson = Encoding.UTF8.GetString(messageBytes);
                    Logger.WriteDebug($"Received message: {messageJson}");

                    ProcessMessage(messageJson);
                }
            }
            catch (Exception ex)
            {
                Logger.WriteError("Error in message listener", ex);
            }
        }

        /// <summary>
        /// 受信したメッセージを処理
        /// </summary>
        private void ProcessMessage(string messageJson)
        {
            try
            {
                var message = JsonSerializer.Deserialize<ChromeMessage>(messageJson);
                
                if (message == null)
                {
                    Logger.WriteError("Failed to deserialize message");
                    return;
                }

                Logger.WriteInfo($"Processing message type: {message.Type}");

                if (message.Type == "new_email")
                {
                    var email = new EmailMessage
                    {
                        Sender = message.Sender ?? "Unknown",
                        Subject = message.Subject ?? "(件名なし)",
                        Snippet = message.Snippet ?? "",
                        Timestamp = message.Timestamp ?? DateTime.Now
                    };

                    Logger.WriteInfo($"New email from: {email.Sender}, Subject: {email.Subject}");
                    
                    // イベントを発火
                    OnEmailReceived?.Invoke(email);
                }

                // レスポンスを送信
                SendResponse(new { success = true, message = "Message received" });
            }
            catch (Exception ex)
            {
                Logger.WriteError("Error processing message", ex);
                SendResponse(new { success = false, error = ex.Message });
            }
        }

        /// <summary>
        /// Chromeにレスポンスを送信
        /// </summary>
        private void SendResponse(object response)
        {
            try
            {
                string json = JsonSerializer.Serialize(response);
                byte[] messageBytes = Encoding.UTF8.GetBytes(json);
                byte[] lengthBytes = BitConverter.GetBytes(messageBytes.Length);

                outputStream.Write(lengthBytes, 0, 4);
                outputStream.Write(messageBytes, 0, messageBytes.Length);
                outputStream.Flush();

                Logger.WriteDebug($"Sent response: {json}");
            }
            catch (Exception ex)
            {
                Logger.WriteError("Error sending response", ex);
            }
        }

        public void Dispose()
        {
            Stop();
        }
    }

    /// <summary>
    /// Chromeから受信するメッセージ
    /// </summary>
    public class ChromeMessage
    {
        public string? Type { get; set; }
        public string? Sender { get; set; }
        public string? Subject { get; set; }
        public string? Snippet { get; set; }
        public DateTime? Timestamp { get; set; }
    }

    /// <summary>
    /// メール情報
    /// </summary>
    public class EmailMessage
    {
        public string Sender { get; set; } = "";
        public string Subject { get; set; } = "";
        public string Snippet { get; set; } = "";
        public DateTime Timestamp { get; set; }
    }
}



// Gmail Monitor for Turing Screen - Background Script (Gmail API版)

let nativePort = null;
let lastHistoryId = null;
let isAuthenticated = false;

// Native Messagingポートを初期化
function initNativeMessaging() {
  try {
    nativePort = chrome.runtime.connectNative('com.turingscreen.gmailmonitor');
    
    nativePort.onMessage.addListener((message) => {
      console.log('Native host response:', message);
    });
    
    nativePort.onDisconnect.addListener(() => {
      console.log('Native host disconnected');
      nativePort = null;
      
      if (chrome.runtime.lastError) {
        console.error('Disconnect error:', chrome.runtime.lastError.message);
      }
      
      // 再接続を試みる（5秒後）
      setTimeout(initNativeMessaging, 5000);
    });
    
    console.log('Native messaging initialized');
  } catch (error) {
    console.error('Failed to initialize native messaging:', error);
  }
}

// アプリにメール情報を送信
function sendEmailToApp(emailData) {
  if (nativePort) {
    try {
      nativePort.postMessage(emailData);
      console.log('Email sent to native app:', emailData);
    } catch (error) {
      console.error('Failed to send message:', error);
    }
  } else {
    console.warn('Native port not connected');
    // ローカルストレージに一時保存
    chrome.storage.local.get(['pendingEmails'], (result) => {
      const pending = result.pendingEmails || [];
      pending.push(emailData);
      chrome.storage.local.set({ pendingEmails: pending });
    });
  }
}

// Googleアカウントで認証
async function authenticate() {
  return new Promise((resolve, reject) => {
    chrome.identity.getAuthToken({ interactive: true }, (token) => {
      if (chrome.runtime.lastError) {
        console.error('Auth error:', chrome.runtime.lastError);
        reject(chrome.runtime.lastError);
        return;
      }
      
      if (token) {
        console.log('Successfully authenticated');
        isAuthenticated = true;
        chrome.storage.local.set({ 
          authToken: token,
          isAuthenticated: true 
        });
        resolve(token);
      } else {
        reject(new Error('No token received'));
      }
    });
  });
}

// トークンを取得（キャッシュから、または再認証）
async function getAuthToken() {
  return new Promise((resolve, reject) => {
    chrome.storage.local.get(['authToken'], (result) => {
      if (result.authToken) {
        resolve(result.authToken);
      } else {
        // トークンがない場合は認証
        authenticate().then(resolve).catch(reject);
      }
    });
  });
}

// Gmail APIでメールを取得
async function fetchNewMessages() {
  try {
    const token = await getAuthToken();
    
    // 最新のメッセージIDを取得
    const listResponse = await fetch(
      'https://gmail.googleapis.com/gmail/v1/users/me/messages?maxResults=1&labelIds=INBOX',
      {
        headers: {
          'Authorization': `Bearer ${token}`
        }
      }
    );
    
    if (listResponse.status === 401) {
      // トークン期限切れ - 再認証
      console.log('Token expired, re-authenticating...');
      chrome.storage.local.remove('authToken');
      isAuthenticated = false;
      return;
    }
    
    if (!listResponse.ok) {
      throw new Error(`API error: ${listResponse.status}`);
    }
    
    const listData = await listResponse.json();
    
    if (!listData.messages || listData.messages.length === 0) {
      console.log('No messages found');
      return;
    }
    
    const latestMessageId = listData.messages[0].id;
    
    // 前回チェック時のメッセージIDと比較
    const result = await chrome.storage.local.get(['lastMessageId']);
    const lastMessageId = result.lastMessageId;
    
    if (lastMessageId === latestMessageId) {
      console.log('No new messages');
      return;
    }
    
    // 新着メールの詳細を取得
    const messageResponse = await fetch(
      `https://gmail.googleapis.com/gmail/v1/users/me/messages/${latestMessageId}?format=full`,
      {
        headers: {
          'Authorization': `Bearer ${token}`
        }
      }
    );
    
    if (!messageResponse.ok) {
      throw new Error(`Message fetch error: ${messageResponse.status}`);
    }
    
    const messageData = await messageResponse.json();
    
    // メール情報を抽出
    const headers = messageData.payload.headers;
    const sender = headers.find(h => h.name === 'From')?.value || 'Unknown';
    const subject = headers.find(h => h.name === 'Subject')?.value || '(件名なし)';
    const snippet = messageData.snippet || '';
    
    console.log('New email detected:', { sender, subject });
    
    // 最後のメッセージIDを保存
    chrome.storage.local.set({ 
      lastMessageId: latestMessageId,
      lastCheck: new Date().toISOString()
    });
    
    // 新着メールとして処理
    if (lastMessageId) { // 初回チェック時は通知しない
      const emailData = {
        type: 'new_email',
        sender: sender,
        subject: subject,
        snippet: snippet,
        timestamp: new Date().toISOString()
      };
      
      // アプリに送信
      sendEmailToApp(emailData);
      
      // Chrome通知を表示
      chrome.notifications.create({
        type: 'basic',
        iconUrl: 'icons/icon128.png',
        title: `新着メール: ${sender}`,
        message: subject,
        priority: 2
      });
    }
    
  } catch (error) {
    console.error('Error fetching messages:', error);
  }
}

// ポップアップからのメッセージを受信
chrome.runtime.onMessage.addListener((request, sender, sendResponse) => {
  console.log('Received message:', request);
  
  if (request.type === 'LOGIN') {
    // ログインリクエスト
    authenticate()
      .then(() => {
        // ログイン成功後、すぐにチェック開始
        startMonitoring();
        sendResponse({ success: true });
      })
      .catch((error) => {
        sendResponse({ success: false, error: error.message });
      });
    return true;
  } else if (request.type === 'LOGOUT') {
    // ログアウト
    chrome.identity.removeCachedAuthToken({ token: request.token || '' }, () => {
      chrome.storage.local.remove(['authToken', 'isAuthenticated', 'lastMessageId']);
      isAuthenticated = false;
      stopMonitoring();
      sendResponse({ success: true });
    });
    return true;
  } else if (request.type === 'TEST_EMAIL') {
    // テストメール送信
    const testEmail = {
      type: 'new_email',
      sender: 'テスト送信者 <test@example.com>',
      subject: 'テストメール',
      snippet: 'これはテストメールです。Turing Screenに表示されているか確認してください。',
      timestamp: new Date().toISOString()
    };
    sendEmailToApp(testEmail);
    sendResponse({ success: true });
  } else if (request.type === 'GET_STATUS') {
    // ステータス取得
    chrome.storage.local.get(['isAuthenticated', 'lastCheck'], (result) => {
      sendResponse({
        isAuthenticated: result.isAuthenticated || false,
        lastCheck: result.lastCheck
      });
    });
    return true;
  }
  
  return true;
});

// 監視を開始
function startMonitoring() {
  console.log('Starting Gmail monitoring...');
  
  // 即座に1回チェック
  fetchNewMessages();
  
  // 60秒ごとにチェック（Gmail API制限を考慮）
  chrome.alarms.create('checkGmail', { periodInMinutes: 1 });
}

// 監視を停止
function stopMonitoring() {
  console.log('Stopping Gmail monitoring...');
  chrome.alarms.clear('checkGmail');
}

// アラームのリスナー
chrome.alarms.onAlarm.addListener((alarm) => {
  if (alarm.name === 'checkGmail') {
    fetchNewMessages();
  }
});

// 拡張機能インストール時
chrome.runtime.onInstalled.addListener(() => {
  console.log('Gmail Monitor extension installed');
  
  chrome.storage.local.set({
    enabled: true,
    pendingEmails: []
  });
  
  initNativeMessaging();
});

// 起動時
chrome.runtime.onStartup.addListener(() => {
  console.log('Gmail Monitor extension started');
  initNativeMessaging();
  
  // 認証済みなら監視開始
  chrome.storage.local.get(['isAuthenticated'], (result) => {
    if (result.isAuthenticated) {
      startMonitoring();
    }
  });
});

// 保留中のメールを送信
function sendPendingEmails() {
  if (!nativePort) return;
  
  chrome.storage.local.get(['pendingEmails'], (result) => {
    const pending = result.pendingEmails || [];
    if (pending.length > 0) {
      pending.forEach(email => {
        nativePort.postMessage(email);
      });
      chrome.storage.local.set({ pendingEmails: [] });
      console.log(`Sent ${pending.length} pending emails`);
    }
  });
}

// 定期的に保留中のメールを送信
setInterval(sendPendingEmails, 10000);


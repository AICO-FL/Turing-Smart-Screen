// Popup Script - Gmail API版

document.addEventListener('DOMContentLoaded', () => {
  const notAuthenticatedView = document.getElementById('notAuthenticatedView');
  const authenticatedView = document.getElementById('authenticatedView');
  const loginBtn = document.getElementById('loginBtn');
  const logoutBtn = document.getElementById('logoutBtn');
  const testBtn = document.getElementById('testBtn');
  const monitoringSpan = document.getElementById('monitoring');
  const lastCheckSpan = document.getElementById('lastCheck');
  
  // ステータスを更新
  function updateStatus() {
    chrome.runtime.sendMessage({ type: 'GET_STATUS' }, (response) => {
      if (response.isAuthenticated) {
        // 認証済み
        notAuthenticatedView.classList.add('hidden');
        authenticatedView.classList.remove('hidden');
        
        if (response.lastCheck) {
          const date = new Date(response.lastCheck);
          lastCheckSpan.textContent = date.toLocaleString('ja-JP', {
            year: 'numeric',
            month: '2-digit',
            day: '2-digit',
            hour: '2-digit',
            minute: '2-digit'
          });
        } else {
          lastCheckSpan.textContent = '未チェック';
        }
        
        monitoringSpan.textContent = '✅ 監視中';
      } else {
        // 未認証
        notAuthenticatedView.classList.remove('hidden');
        authenticatedView.classList.add('hidden');
      }
    });
  }
  
  // ログインボタン
  loginBtn.addEventListener('click', () => {
    loginBtn.disabled = true;
    loginBtn.textContent = '🔄 認証中...';
    
    chrome.runtime.sendMessage({ type: 'LOGIN' }, (response) => {
      if (response.success) {
        loginBtn.textContent = '✅ 接続完了！';
        setTimeout(() => {
          updateStatus();
          loginBtn.disabled = false;
          loginBtn.textContent = '🚀 Googleで接続する';
        }, 1000);
      } else {
        loginBtn.textContent = '❌ エラー';
        alert('認証に失敗しました: ' + (response.error || '不明なエラー'));
        setTimeout(() => {
          loginBtn.disabled = false;
          loginBtn.textContent = '🚀 Googleで接続する';
        }, 2000);
      }
    });
  });
  
  // ログアウトボタン
  logoutBtn.addEventListener('click', () => {
    if (confirm('Gmail監視を停止してログアウトしますか？')) {
      logoutBtn.disabled = true;
      logoutBtn.textContent = 'ログアウト中...';
      
      chrome.runtime.sendMessage({ type: 'LOGOUT' }, (response) => {
        if (response.success) {
          updateStatus();
          logoutBtn.disabled = false;
          logoutBtn.textContent = '🚪 ログアウト';
        }
      });
    }
  });
  
  // テストボタン
  testBtn.addEventListener('click', () => {
    testBtn.disabled = true;
    testBtn.textContent = '📤 送信中...';
    
    chrome.runtime.sendMessage({ type: 'TEST_EMAIL' }, (response) => {
      if (response.success) {
        testBtn.textContent = '✅ 送信完了！';
        setTimeout(() => {
          testBtn.disabled = false;
          testBtn.textContent = '✉️ テストメール送信';
        }, 2000);
      }
    });
  });
  
  // 初回更新
  updateStatus();
  
  // 定期更新（5秒ごと）
  setInterval(updateStatus, 5000);
});


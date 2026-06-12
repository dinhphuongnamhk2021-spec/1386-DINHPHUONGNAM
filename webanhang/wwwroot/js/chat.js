/**
 * chat.js - Xử lý nhắn tin thời gian thực (SignalR)
 * Tính năng: mở chat modal, gửi/nhận tin, badge chưa đọc, toast notification
 */

(function () {
    'use strict';

    let connection = null;
    let currentOrderId = null;
    let currentUserId = null;
    let currentTargetUserId = null;

    // ─── Khởi tạo kết nối SignalR ─────────────────────────────────────────────
    function initSignalR() {
        connection = new signalR.HubConnectionBuilder()
            .withUrl('/chathub')
            .withAutomaticReconnect()
            .build();

        connection.on('ReceiveMessage', (msg) => {
            appendMessage(msg);
            
            // Broadcast custom event for other pages (like /Order/Messages)
            window.dispatchEvent(new CustomEvent('chat:messageReceived', { detail: msg }));

            if (msg.orderId !== currentOrderId || !isChatOpen()) {
                showToast(`💬 ${msg.senderName}: ${msg.content.substring(0, 60)}...`);
                incrementBadge();
            }
        });

                connection.on('NewMessageNotification', (data) => {
            const contextText = data.orderId === 0 ? 'Hỗ trợ chung' : `Đơn #${data.orderId}`;
            showToast(`💬 Tin nhắn mới từ ${data.senderName} (${contextText})`);
            incrementBadge();
            // Set context for admin to reply to this user
            currentOrderId = 0;
            currentTargetUserId = data.senderId;
            joinChatGroup(0, data.senderId);
        });

        connection.onreconnected(() => {
            if (currentOrderId !== null) joinChat(currentOrderId, currentTargetUserId);
        });

        connection.start().then(() => {
            console.log('[Chat] SignalR connected');
            fetchUnreadCount();
        }).catch(err => console.error('[Chat] SignalR error:', err));
    }

    function joinChat(orderId, targetUserId) {
        if (connection && connection.state === signalR.HubConnectionState.Connected) {
            connection.invoke('JoinOrderChat', orderId, targetUserId || null).catch(console.error);
        }
    }

    // ─── Mở Chat Modal ─────────────────────────────────────────────────────────
    window.openChatModal = function (orderId, targetUserId) {
        currentOrderId = orderId;
        currentTargetUserId = targetUserId || null;
        currentUserId = window.__currentUserId;

        const modal = document.getElementById('chatModal');
        const msgContainer = document.getElementById('chatMessages');
        if (!modal) return;

        modal.classList.add('chat-open');

        // Check if admin is opening general chat without target user ID
        const isAdmin = window.__isAdmin === true;

        if (orderId === 0 && !currentTargetUserId && isAdmin) {
            // Admin is opening general chat list
            document.getElementById('chatOrderLabel').textContent = `Hỗ trợ trực tuyến`;
            msgContainer.innerHTML = '<div class="chat-loading">Đang tải danh sách cuộc trò chuyện...</div>';
            
            // Hide input area when showing list
            const inputArea = document.querySelector('.chat-input-area');
            if (inputArea) inputArea.style.display = 'none';

            fetch('/api/message/conversations')
                .then(r => r.json())
                .then(convs => {
                    msgContainer.innerHTML = '';
                    if (convs.length === 0) {
                        msgContainer.innerHTML = '<div class="chat-empty">Không có yêu cầu hỗ trợ nào.</div>';
                    } else {
                        convs.forEach(c => {
                            const item = document.createElement('div');
                            item.className = 'chat-conversation-item';
                            item.style = 'padding: 12px; border-bottom: 1px solid var(--chat-border); cursor: pointer; display: flex; justify-content: space-between; align-items: center; transition: background 0.2s;';
                            item.innerHTML = `
                                <div>
                                    <strong style="color: var(--chat-accent); display: block;">${escapeHtml(c.userName)}</strong>
                                    <span style="font-size: 12px; color: var(--chat-muted);">${escapeHtml(c.lastMessage)}</span>
                                </div>
                                <div style="text-align: right;">
                                    <span style="font-size: 10px; color: var(--chat-muted); display: block;">${c.sentAt}</span>
                                    ${c.unreadCount > 0 ? `<span class="badge bg-danger" style="font-size: 10px; border-radius: 10px; padding: 2px 6px;">${c.unreadCount}</span>` : ''}
                                </div>
                            `;
                            item.addEventListener('click', () => {
                                window.openChatModal(0, c.userId);
                            });
                            msgContainer.appendChild(item);
                        });
                    }
                })
                .catch(() => {
                    msgContainer.innerHTML = '<div class="chat-error">Lỗi khi tải danh sách hội thoại.</div>';
                });

            resetBadge();
            return;
        }

        // Show input area if it was hidden
        const inputArea = document.querySelector('.chat-input-area');
        if (inputArea) inputArea.style.display = 'flex';

        if (orderId === 0) {
            // General Chat between customer and admin
            if (isAdmin) {
                document.getElementById('chatOrderLabel').innerHTML = `<button onclick="window.openChatModal(0)" class="btn btn-sm btn-link p-0 text-decoration-none me-2" style="color: var(--chat-muted); font-size:18px; border:none; background:none;">←</button> Chat với Khách`;
            } else {
                document.getElementById('chatOrderLabel').textContent = `Hỗ trợ từ cửa hàng`;
            }
        } else {
            document.getElementById('chatOrderLabel').textContent = `Đơn #${orderId}`;
        }

        msgContainer.innerHTML = '<div class="chat-loading">Đang tải tin nhắn...</div>';

        // Tải lịch sử
        let fetchUrl = `/api/message/${orderId}`;
        if (orderId === 0 && currentTargetUserId) {
            fetchUrl += `?userId=${currentTargetUserId}`;
        }

        fetch(fetchUrl)
            .then(r => r.json())
            .then(msgs => {
                msgContainer.innerHTML = '';
                if (msgs.length === 0) {
                    msgContainer.innerHTML = '<div class="chat-empty">Chưa có tin nhắn nào. Hãy bắt đầu cuộc trò chuyện!</div>';
                } else {
                    msgs.forEach(appendMessage);
                }
                scrollToBottom();
            })
            .catch(() => {
                msgContainer.innerHTML = '<div class="chat-error">Không thể tải tin nhắn. Vui lòng thử lại.</div>';
            });

        joinChat(orderId, currentTargetUserId);
        resetBadge();
    };

    window.closeChatModal = function () {
        const modal = document.getElementById('chatModal');
        if (modal) modal.classList.remove('chat-open');
        currentOrderId = null;
        currentTargetUserId = null;
    };

    // ─── Gửi tin nhắn ──────────────────────────────────────────────────────────
    window.sendChatMessage = function () {
        const input = document.getElementById('chatInput');
        if (!input || currentOrderId === null) return;

        const content = input.value.trim();
        if (!content || content.length > 2000) return;

        input.value = '';
        input.disabled = true;

        if (connection && connection.state === signalR.HubConnectionState.Connected) {
            connection.invoke('SendMessage', currentOrderId, content, currentTargetUserId)
                .catch(() => fallbackSend(currentOrderId, content, currentTargetUserId))
                .finally(() => { input.disabled = false; input.focus(); });
        } else {
            fallbackSend(currentOrderId, content, currentTargetUserId).finally(() => {
                input.disabled = false;
                input.focus();
            });
        }
    };

    function fallbackSend(orderId, content, targetUserId) {
        return fetch('/api/message', {
            method: 'POST',
            headers: { 'Content-Type': 'application/json', 'RequestVerificationToken': getAntiForgeryToken() },
            body: JSON.stringify({ orderId, content, targetUserId })
        })
            .then(r => r.json())
            .then(msg => appendMessage(msg))
            .catch(console.error);
    }

    window.sendDirectChat = function(orderId, content, targetUserId) {
        if (connection && connection.state === signalR.HubConnectionState.Connected) {
            return connection.invoke('SendMessage', orderId, content, targetUserId || null);
        } else {
            return fallbackSend(orderId, content, targetUserId || null);
        }
    };
    window.joinChatGroup = function(orderId, targetUserId) {
        if (connection && connection.state === signalR.HubConnectionState.Connected) {
            connection.invoke('JoinOrderChat', orderId, targetUserId || null).catch(console.error);
        } else {
            // Nếu chưa kết nối, thử đợi rồi join sau
            setTimeout(() => {
                if (connection && connection.state === signalR.HubConnectionState.Connected) {
                    connection.invoke('JoinOrderChat', orderId, targetUserId || null).catch(console.error);
                }
            }, 1500);
        }
    };
    // ─── Render tin nhắn ───────────────────────────────────────────────────────
    function appendMessage(msg) {
        const container = document.getElementById('chatMessages');
        if (!container) return;

        const isMine = msg.senderId === currentUserId;
        const div = document.createElement('div');
        div.className = `chat-bubble ${isMine ? 'chat-bubble--mine' : 'chat-bubble--theirs'}`;

        div.innerHTML = `
            <div class="chat-bubble__meta">
                <span class="chat-bubble__name">${escapeHtml(msg.senderName)}${msg.isAdmin ? ' 🛒 <em>(Người bán)</em>' : ''}</span>
                <span class="chat-bubble__time">${msg.sentAt}</span>
            </div>
            <div class="chat-bubble__content">${escapeHtml(msg.content)}</div>
        `;

        // Xóa placeholder nếu còn
        const empty = container.querySelector('.chat-empty, .chat-loading');
        if (empty) empty.remove();

        container.appendChild(div);
        scrollToBottom();
    }

    // ─── Helpers ───────────────────────────────────────────────────────────────
    function scrollToBottom() {
        const c = document.getElementById('chatMessages');
        if (c) c.scrollTop = c.scrollHeight;
    }

    function isChatOpen() {
        const modal = document.getElementById('chatModal');
        return modal && modal.classList.contains('chat-open');
    }

    function escapeHtml(text) {
        return text.replace(/&/g, '&amp;').replace(/</g, '&lt;').replace(/>/g, '&gt;').replace(/"/g, '&quot;');
    }

    function getAntiForgeryToken() {
        const el = document.querySelector('input[name="__RequestVerificationToken"]');
        return el ? el.value : '';
    }

    // ─── Badge chưa đọc ────────────────────────────────────────────────────────
    function fetchUnreadCount() {
        fetch('/api/message/unread-count')
            .then(r => r.json())
            .then(data => updateBadge(data.count))
            .catch(() => { });
    }

    function updateBadge(count) {
        const badge = document.getElementById('chatBadge');
        if (!badge) return;
        if (count > 0) {
            badge.textContent = count > 99 ? '99+' : count;
            badge.style.display = 'flex';
        } else {
            badge.style.display = 'none';
        }
    }

    function incrementBadge() {
        const badge = document.getElementById('chatBadge');
        if (!badge) return;
        const current = parseInt(badge.textContent) || 0;
        updateBadge(current + 1);
    }

    function resetBadge() {
        updateBadge(0);
    }

    // ─── Toast Notification ────────────────────────────────────────────────────
    function showToast(message) {
        let container = document.getElementById('chatToastContainer');
        if (!container) {
            container = document.createElement('div');
            container.id = 'chatToastContainer';
            document.body.appendChild(container);
        }

        const toast = document.createElement('div');
        toast.className = 'chat-toast';
        toast.textContent = message;
        container.appendChild(toast);

        // Trigger animation
        requestAnimationFrame(() => toast.classList.add('chat-toast--visible'));

        setTimeout(() => {
            toast.classList.remove('chat-toast--visible');
            setTimeout(() => toast.remove(), 400);
        }, 4000);
    }

    // ─── Enter để gửi ──────────────────────────────────────────────────────────
    document.addEventListener('DOMContentLoaded', () => {
        const input = document.getElementById('chatInput');
        if (input) {
            input.addEventListener('keydown', (e) => {
                if (e.key === 'Enter' && !e.shiftKey) {
                    e.preventDefault();
                    window.sendChatMessage();
                }
            });
        }

        // Khởi tạo SignalR nếu user đã đăng nhập
        const chatNav = document.getElementById('chatNavBtn');
        if (chatNav) initSignalR();
    });

    // Refresh badge mỗi 30 giây
    setInterval(() => {
        if (!isChatOpen()) fetchUnreadCount();
    }, 30000);

})();

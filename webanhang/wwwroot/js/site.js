(function () {
    const CART_KEY = 'techstyle_cart';
    const ORDERS_KEY = 'techstyle_orders';
    const PLACEHOLDER_IMG = 'https://images.unsplash.com/photo-1523275335684-37898b6baf30?q=80&w=800&auto=format&fit=crop';

    const STATUS_LABELS = {
        pending: 'Chờ xác nhận',
        confirmed: 'Đã xác nhận',
        shipping: 'Đang giao hàng',
        delivered: 'Đã giao hàng',
        cancelled: 'Đã hủy'
    };

    const STATUS_CLASS = {
        pending: 'status-pending',
        confirmed: 'status-confirmed',
        shipping: 'status-shipping',
        delivered: 'status-delivered',
        cancelled: 'status-cancelled'
    };

    function formatMoney(n) {
        return Number(n).toLocaleString('vi-VN') + '₫';
    }

    function formatDate(iso) {
        const d = new Date(iso);
        return d.toLocaleString('vi-VN', {
            day: '2-digit', month: '2-digit', year: 'numeric',
            hour: '2-digit', minute: '2-digit'
        });
    }

    function escapeHtml(s) {
        const div = document.createElement('div');
        div.textContent = s;
        return div.innerHTML;
    }

    function getCart() {
        try {
            return JSON.parse(localStorage.getItem(CART_KEY) || '[]');
        } catch {
            return [];
        }
    }

    function saveCart(cart) {
        localStorage.setItem(CART_KEY, JSON.stringify(cart));
        updateBadge();
    }

    function getOrders() {
        try {
            return JSON.parse(localStorage.getItem(ORDERS_KEY) || '[]');
        } catch {
            return [];
        }
    }

    function saveOrders(orders) {
        localStorage.setItem(ORDERS_KEY, JSON.stringify(orders));
    }

    function updateBadge() {
        const cart = getCart();
        const total = cart.reduce((s, i) => s + i.qty, 0);
        const badge = document.getElementById('cartBadge');
        if (badge) badge.textContent = total > 99 ? '99+' : total;
    }

    function showToast(message) {
        const container = document.getElementById('toastContainer');
        if (!container) return;
        const toast = document.createElement('div');
        toast.className = 'shop-toast';
        toast.innerHTML = '<i class="bi bi-check-circle-fill"></i> ' + escapeHtml(message);
        container.appendChild(toast);
        setTimeout(() => toast.remove(), 2500);
    }

    function readProductFromBtn(btn) {
        return {
            id: parseInt(btn.getAttribute('data-product-id') || '0', 10),
            name: btn.getAttribute('data-product') || 'Sản phẩm',
            price: parseFloat(btn.getAttribute('data-product-price') || '0'),
            imageUrl: btn.getAttribute('data-product-image') || PLACEHOLDER_IMG
        };
    }

    function addToCart(item, qty) {
        qty = qty || 1;
        const cart = getCart();
        const existing = cart.find(c => c.id === item.id);
        if (existing) {
            existing.qty += qty;
        } else {
            cart.push({
                id: item.id,
                name: item.name,
                price: item.price,
                imageUrl: item.imageUrl,
                qty: qty
            });
        }
        saveCart(cart);
        showToast('Đã thêm "' + item.name + '" vào giỏ');
    }

    function removeFromCart(productId) {
        saveCart(getCart().filter(c => c.id !== productId));
    }

    function updateCartQty(productId, qty) {
        const cart = getCart();
        const item = cart.find(c => c.id === productId);
        if (!item) return;
        if (qty < 1) {
            removeFromCart(productId);
        } else {
            item.qty = qty;
            saveCart(cart);
        }
    }

    function cartSubtotal(cart) {
        return cart.reduce((s, i) => s + i.price * i.qty, 0);
    }

    function generateOrderId() {
        const now = new Date();
        const p = n => String(n).padStart(2, '0');
        return 'TS' + now.getFullYear() + p(now.getMonth() + 1) + p(now.getDate()) +
            p(now.getHours()) + p(now.getMinutes()) + p(now.getSeconds());
    }

    function placeOrder() {
        const cart = getCart();
        if (!cart.length) {
            showToast('Giỏ hàng trống');
            return;
        }
        const name = (document.getElementById('checkoutName')?.value || '').trim();
        const phone = (document.getElementById('checkoutPhone')?.value || '').trim();
        const address = (document.getElementById('checkoutAddress')?.value || '').trim();

        if (!name || !phone || !address) {
            showToast('Vui lòng điền đầy đủ thông tin giao hàng');
            return;
        }

        const order = {
            id: generateOrderId(),
            createdAt: new Date().toISOString(),
            status: 'pending',
            customerName: name,
            customerPhone: phone,
            customerAddress: address,
            items: cart.map(i => ({ ...i })),
            total: cartSubtotal(cart)
        };

        const orders = getOrders();
        orders.unshift(order);
        saveOrders(orders);
        saveCart([]);

        showToast('Đặt hàng thành công!');
        setTimeout(function () {
            window.location.href = '/Order/Detail/' + order.id;
        }, 800);
    }

    function renderCartPage() {
        const cart = getCart();
        const empty = document.getElementById('cartEmpty');
        const content = document.getElementById('cartContent');
        const list = document.getElementById('cartItemsList');
        const summary = document.getElementById('cartSummaryText');

        if (!list) return;

        if (!cart.length) {
            empty?.classList.remove('d-none');
            content?.classList.add('d-none');
            if (summary) summary.textContent = '0 sản phẩm';
            return;
        }

        empty?.classList.add('d-none');
        content?.classList.remove('d-none');

        const totalQty = cart.reduce((s, i) => s + i.qty, 0);
        if (summary) summary.textContent = totalQty + ' sản phẩm trong giỏ';

        list.innerHTML = cart.map(item => `
            <div class="cart-line-item" data-id="${item.id}">
                <img src="${escapeHtml(item.imageUrl)}" alt="" class="cart-line-img"
                     onerror="this.src='${PLACEHOLDER_IMG}'" />
                <div class="cart-line-info">
                    <a href="/Product/Display/${item.id}" class="cart-line-name">${escapeHtml(item.name)}</a>
                    <div class="cart-line-price">${formatMoney(item.price)}</div>
                    <div class="qty-control cart-qty-control">
                        <button type="button" class="qty-btn cart-qty-minus" data-id="${item.id}">−</button>
                        <input type="number" value="${item.qty}" min="1" max="99" readonly data-id="${item.id}" />
                        <button type="button" class="qty-btn cart-qty-plus" data-id="${item.id}">+</button>
                    </div>
                </div>
                <div class="cart-line-right">
                    <div class="cart-line-total">${formatMoney(item.price * item.qty)}</div>
                    <button type="button" class="cart-line-remove" data-id="${item.id}" title="Xóa">
                        <i class="bi bi-trash3"></i>
                    </button>
                </div>
            </div>
        `).join('');

        const sub = cartSubtotal(cart);
        const subEl = document.getElementById('cartSubtotal');
        const totalEl = document.getElementById('cartTotal');
        if (subEl) subEl.textContent = formatMoney(sub);
        if (totalEl) totalEl.textContent = formatMoney(sub);

        list.querySelectorAll('.cart-qty-minus').forEach(btn => {
            btn.addEventListener('click', function () {
                const id = parseInt(btn.dataset.id, 10);
                const item = getCart().find(c => c.id === id);
                if (item) updateCartQty(id, item.qty - 1);
                renderCartPage();
            });
        });
        list.querySelectorAll('.cart-qty-plus').forEach(btn => {
            btn.addEventListener('click', function () {
                const id = parseInt(btn.dataset.id, 10);
                const item = getCart().find(c => c.id === id);
                if (item) updateCartQty(id, item.qty + 1);
                renderCartPage();
            });
        });
        list.querySelectorAll('.cart-line-remove').forEach(btn => {
            btn.addEventListener('click', function () {
                removeFromCart(parseInt(btn.dataset.id, 10));
                renderCartPage();
                showToast('Đã xóa khỏi giỏ');
            });
        });
    }

    function renderOrdersPage(filter) {
        filter = filter || 'all';
        let orders = getOrders();
        const empty = document.getElementById('ordersEmpty');
        const list = document.getElementById('ordersList');
        if (!list) return;

        if (filter !== 'all') {
            orders = orders.filter(o => o.status === filter);
        }

        if (!orders.length) {
            empty?.classList.remove('d-none');
            list.innerHTML = '';
            return;
        }

        empty?.classList.add('d-none');
        list.innerHTML = orders.map(order => {
            const itemCount = order.items.reduce((s, i) => s + i.qty, 0);
            const displayItems = order.items.slice(0, 3);
            const hasMore = order.items.length > 3;
            return `
                <a href="/Order/Detail/${order.id}" class="order-card text-decoration-none">
                    <div class="order-card-header">
                        <span class="order-card-id"><i class="bi bi-receipt"></i> ${escapeHtml(order.id)}</span>
                        <span class="order-status-badge ${STATUS_CLASS[order.status] || ''}">${STATUS_LABELS[order.status] || order.status}</span>
                    </div>
                    <div class="order-card-body">
                        <div class="order-items-preview">
                            ${displayItems.map(item => `
                                <img src="${escapeHtml(item.imageUrl)}" alt="" class="order-card-img-sm" onerror="this.src='${PLACEHOLDER_IMG}'" />
                            `).join('')}
                            ${hasMore ? `<div class="order-more-badge">+${order.items.length - 3}</div>` : ''}
                        </div>
                        <div>
                            <div class="order-card-meta">${itemCount} sản phẩm · ${formatDate(order.createdAt)}</div>
                            <div class="order-card-total">${formatMoney(order.total)}</div>
                        </div>
                    </div>
                    <div class="order-card-footer">
                        Xem chi tiết <i class="bi bi-chevron-right"></i>
                    </div>
                </a>
            `;
        }).join('');
    }

    function buildTimeline(status) {
        const steps = [
            { key: 'pending', icon: 'bi-hourglass-split', label: 'Chờ xác nhận' },
            { key: 'confirmed', icon: 'bi-check-circle', label: 'Đã xác nhận' },
            { key: 'shipping', icon: 'bi-truck', label: 'Đang giao hàng' },
            { key: 'delivered', icon: 'bi-house-check', label: 'Đã giao hàng' }
        ];
        const order = ['pending', 'confirmed', 'shipping', 'delivered'];
        const cancelled = status === 'cancelled';
        let activeIdx = order.indexOf(status);
        if (cancelled) activeIdx = -1;

        return steps.map((step, idx) => {
            let cls = 'timeline-step';
            if (cancelled) cls += ' timeline-cancelled';
            else if (idx < activeIdx) cls += ' timeline-done';
            else if (idx === activeIdx) cls += ' timeline-active';
            return `
                <div class="${cls}">
                    <div class="timeline-icon"><i class="bi ${step.icon}"></i></div>
                    <div class="timeline-label">${step.label}</div>
                </div>
            `;
        }).join('');
    }

    function renderOrderDetail(orderId) {
        const order = getOrders().find(o => o.id === orderId);
        const notFound = document.getElementById('orderNotFound');
        const content = document.getElementById('orderDetailContent');

        if (!order) {
            notFound?.classList.remove('d-none');
            content?.classList.add('d-none');
            return;
        }

        notFound?.classList.add('d-none');
        content?.classList.remove('d-none');

        const set = (id, text) => {
            const el = document.getElementById(id);
            if (el) el.textContent = text;
        };

        set('orderIdTitle', order.id);
        set('breadcrumbOrderId', order.id);
        set('orderCreatedAt', formatDate(order.createdAt));
        set('orderTotal', formatMoney(order.total));

        const badge = document.getElementById('orderStatusBadge');
        if (badge) {
            badge.className = 'order-status-badge ' + (STATUS_CLASS[order.status] || '');
            badge.textContent = STATUS_LABELS[order.status] || order.status;
        }

        const timeline = document.getElementById('orderTimeline');
        if (timeline) {
            if (order.status === 'cancelled') {
                timeline.innerHTML = '<div class="order-cancelled-msg"><i class="bi bi-x-circle"></i> Đơn hàng đã bị hủy</div>' + buildTimeline('cancelled');
            } else {
                timeline.innerHTML = buildTimeline(order.status);
            }
        }

        const itemsList = document.getElementById('orderItemsList');
        if (itemsList) {
            itemsList.innerHTML = order.items.map(item => `
                <div class="cart-line-item order-line-item">
                    <img src="${escapeHtml(item.imageUrl)}" alt="" class="cart-line-img"
                         onerror="this.src='${PLACEHOLDER_IMG}'" />
                    <div class="cart-line-info">
                        <div class="cart-line-name">${escapeHtml(item.name)}</div>
                        <div class="text-muted small">x${item.qty} · ${formatMoney(item.price)}</div>
                    </div>
                    <div class="cart-line-total">${formatMoney(item.price * item.qty)}</div>
                </div>
            `).join('');
        }

        const shipping = document.getElementById('orderShippingInfo');
        if (shipping) {
            shipping.innerHTML = `
                <p><strong>Người nhận:</strong> ${escapeHtml(order.customerName)}</p>
                <p><strong>Điện thoại:</strong> ${escapeHtml(order.customerPhone)}</p>
                <p><strong>Địa chỉ:</strong> ${escapeHtml(order.customerAddress)}</p>
            `;
        }

        const actions = document.getElementById('orderActions');
        if (actions) {
            if (order.status === 'pending') {
                actions.innerHTML = `
                    <button type="button" class="btn-premium btn-premium-danger" id="btnCancelOrder">
                        <i class="bi bi-x-circle"></i> Hủy đơn hàng
                    </button>
                `;
                document.getElementById('btnCancelOrder')?.addEventListener('click', function () {
                    if (!confirm('Bạn có chắc muốn hủy đơn hàng này?')) return;
                    const orders = getOrders();
                    const o = orders.find(x => x.id === orderId);
                    if (o) {
                        o.status = 'cancelled';
                        saveOrders(orders);
                        showToast('Đã hủy đơn hàng');
                        renderOrderDetail(orderId);
                    }
                });
            } else if (order.status === 'cancelled') {
                actions.innerHTML = '';
            } else {
                actions.innerHTML = '<span class="text-muted small"><i class="bi bi-info-circle"></i> Liên hệ 1900 xxxx nếu cần hỗ trợ.</span>';
            }
        }

        // Demo: tự động tiến trạng thái sau vài giây (chỉ đơn pending mới tạo)
        if (order.status === 'pending') {
            setTimeout(function () {
                advanceOrderStatus(orderId, 'confirmed');
            }, 3000);
        }
    }

    function advanceOrderStatus(orderId, newStatus) {
        const orders = getOrders();
        const order = orders.find(o => o.id === orderId);
        if (!order || order.status !== 'pending' || newStatus !== 'confirmed') return;
        if (order.status === 'pending') {
            order.status = 'confirmed';
            saveOrders(orders);
            if (window.location.pathname.indexOf(orderId) >= 0) {
                renderOrderDetail(orderId);
            }
            setTimeout(function () {
                order.status = 'shipping';
                saveOrders(orders);
                if (window.location.pathname.indexOf(orderId) >= 0) renderOrderDetail(orderId);
                setTimeout(function () {
                    order.status = 'delivered';
                    saveOrders(orders);
                    if (window.location.pathname.indexOf(orderId) >= 0) renderOrderDetail(orderId);
                }, 4000);
            }, 4000);
        }
    }

    function bindGlobal() {
        updateBadge();

        document.querySelectorAll('.btn-cart-add').forEach(function (btn) {
            btn.addEventListener('click', function (e) {
                e.preventDefault();
                e.stopPropagation();
                const p = readProductFromBtn(btn);
                const qtyInput = document.getElementById('qtyInput');
                const qty = qtyInput ? parseInt(qtyInput.value, 10) || 1 : 1;
                addToCart(p, qty);
            });
        });

        document.querySelectorAll('.btn-buy-now').forEach(function (btn) {
            btn.addEventListener('click', function (e) {
                e.preventDefault();
                const p = readProductFromBtn(btn);
                const qtyInput = document.getElementById('qtyInput');
                const qty = qtyInput ? parseInt(qtyInput.value, 10) || 1 : 1;
                addToCart(p, qty);
                window.location.href = '/Cart';
            });
        });

        document.querySelectorAll('#orderFilterTabs .filter-tab').forEach(function (tab) {
            tab.addEventListener('click', function () {
                document.querySelectorAll('#orderFilterTabs .filter-tab').forEach(t => t.classList.remove('active'));
                tab.classList.add('active');
                renderOrdersPage(tab.dataset.filter);
            });
        });
    }

    window.TechStyleCart = {
        showToast: showToast,
        renderCartPage: renderCartPage,
        renderOrdersPage: renderOrdersPage,
        renderOrderDetail: renderOrderDetail,
        placeOrder: placeOrder,
        getCart: getCart,
        addToCart: addToCart
    };

    document.addEventListener('DOMContentLoaded', bindGlobal);
})();

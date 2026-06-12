(function () {
    const CART_KEY = 'techstyle_cart';
    const ORDERS_KEY = 'techstyle_orders'; // Vẫn giữ list orderNumbers ở đây để Khách vãng lai xem lại đơn hàng của họ
    const PLACEHOLDER_IMG = 'https://images.unsplash.com/photo-1523275335684-37898b6baf30?q=80&w=800&auto=format&fit=crop';

    // Dữ liệu Tỉnh/Thành phố -> Quận/Huyện -> Phường/Xã cho Dropdown phân cấp
    const PROVINCES_DATA = {
        "HCM": {
            name: "Thành phố Hồ Chí Minh",
            districts: {
                "Q1": {
                    name: "Quận 1",
                    wards: ["Phường Bến Nghé", "Phường Bến Thành", "Phường Đa Kao", "Phường Tân Định"]
                },
                "Q7": {
                    name: "Quận 7",
                    wards: ["Phường Tân Phong", "Phường Phú Mỹ", "Phường Tân Kiểng", "Phường Tân Thuận Đông"]
                },
                "BT": {
                    name: "Quận Bình Thạnh",
                    wards: ["Phường 25", "Phường 26", "Phường 15", "Phường 27"]
                }
            }
        },
        "HN": {
            name: "Thành phố Hà Nội",
            districts: {
                "HK": {
                    name: "Quận Hoàn Kiếm",
                    wards: ["Phường Hàng Trống", "Phường Hàng Bạc", "Phường Hàng Bông", "Phường Tràng Tiền"]
                },
                "CG": {
                    name: "Quận Cầu Giấy",
                    wards: ["Phường Dịch Vọng", "Phường Mai Dịch", "Phường Quan Hoa", "Phường Nghĩa Tân"]
                },
                "TX": {
                    name: "Quận Thanh Xuân",
                    wards: ["Phường Khương Mai", "Phường Thanh Xuân Bắc", "Phường Thượng Đình", "Phường Nhân Chính"]
                }
            }
        },
        "DN": {
            name: "Thành phố Đà Nẵng",
            districts: {
                "HC": {
                    name: "Quận Hải Châu",
                    wards: ["Phường Thạch Thang", "Phường Hòa Cường Bắc", "Phường Phước Ninh", "Phường Hải Châu I"]
                },
                "TK": {
                    name: "Quận Thanh Khê",
                    wards: ["Phường Vĩnh Trung", "Phường Thạc Gián", "Phường Chính Gián", "Phường Tân Chính"]
                }
            }
        }
    };

    // Danh sách sản phẩm gợi ý bán chéo (Cross-selling)
    const SUGGESTED_PRODUCTS = [
        { id: 3, name: "AirPods Pro 2 USB-C", price: 6500000, imageUrl: "https://images.unsplash.com/photo-1588444839799-eb6cd27e3e26?q=80&w=800&auto=format&fit=crop" },
        { id: 6, name: "Apple Watch Ultra 2", price: 18990000, imageUrl: "https://images.unsplash.com/photo-1434493789847-2f02dc6ca35d?q=80&w=800&auto=format&fit=crop" },
        { id: 8, name: "Sony WH-1000XM5", price: 7490000, imageUrl: "https://images.unsplash.com/photo-1505740420928-5e560c06d30e?q=80&w=800&auto=format&fit=crop" },
        { id: 1, name: "iPhone 15 Pro Max", price: 35000000, imageUrl: "https://images.unsplash.com/photo-1695048133142-1a20484d2569?q=80&w=800&auto=format&fit=crop" }
    ];

    let appliedDiscount = 0;
    let appliedCouponCode = "";

    const STATUS_LABELS = {
        pending: 'Chờ xác nhận',
        confirmed: 'Đã xác nhận',
        shipped: 'Đã gửi hàng',
        shipping: 'Đang vận chuyển',
        delivered: 'Đã giao',
        cancelled: 'Đã hủy'
    };

    const STATUS_CLASS = {
        pending: 'status-pending',
        confirmed: 'status-confirmed',
        shipped: 'status-shipping',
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
        if (!s) return '';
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

    function getLocalOrderNumbers() {
        try {
            return JSON.parse(localStorage.getItem(ORDERS_KEY) || '[]');
        } catch {
            return [];
        }
    }

    function addLocalOrderNumber(num) {
        const list = getLocalOrderNumbers();
        if (!list.includes(num)) {
            list.unshift(num);
            localStorage.setItem(ORDERS_KEY, JSON.stringify(list));
        }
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

    // Áp dụng mã giảm giá qua API
    function applyCoupon() {
        const codeInput = document.getElementById('couponInput');
        const code = (codeInput?.value || '').trim().toUpperCase();
        const msgEl = document.getElementById('couponMessage');

        if (!code) {
            if (msgEl) {
                msgEl.className = 'small mt-1 text-danger';
                msgEl.textContent = 'Vui lòng nhập mã giảm giá';
                msgEl.classList.remove('d-none');
            }
            return;
        }

        const subtotal = cartSubtotal(getCart());

        fetch('/api/orders/apply-coupon', {
            method: 'POST',
            headers: { 'Content-Type': 'application/json' },
            body: JSON.stringify({ Code: code, Subtotal: subtotal })
        })
        .then(res => res.json())
        .then(data => {
            if (msgEl) msgEl.classList.remove('d-none');
            if (data.success) {
                appliedDiscount = data.discount;
                appliedCouponCode = code;

                if (msgEl) {
                    msgEl.className = 'small mt-1 text-success';
                    msgEl.textContent = data.message;
                }

                // Cập nhật giao diện tóm tắt hóa đơn
                const discRow = document.getElementById('summaryDiscountRow');
                const discVal = document.getElementById('cartDiscount');
                const summaryCode = document.getElementById('summaryCouponCode');

                if (discRow) discRow.classList.remove('d-none');
                if (summaryCode) summaryCode.textContent = code;
                if (discVal) discVal.textContent = '-' + formatMoney(appliedDiscount);

                updateCheckoutTotals();
            } else {
                appliedDiscount = 0;
                appliedCouponCode = "";

                if (msgEl) {
                    msgEl.className = 'small mt-1 text-danger';
                    msgEl.textContent = data.message;
                }

                const discRow = document.getElementById('summaryDiscountRow');
                if (discRow) discRow.classList.add('d-none');

                updateCheckoutTotals();
            }
        })
        .catch(err => {
            console.error(err);
            showToast('Lỗi khi áp dụng mã giảm giá');
        });
    }

    function updateCheckoutTotals() {
        const cart = getCart();
        const sub = cartSubtotal(cart);
        const total = Math.max(0, sub - appliedDiscount);

        const subEl = document.getElementById('cartSubtotal');
        const totalEl = document.getElementById('cartTotal');

        if (subEl) subEl.textContent = formatMoney(sub);
        if (totalEl) totalEl.textContent = formatMoney(total);

        // Cập nhật giá trị hiển thị chuyển khoản nếu đang chọn
        const bankAmt = document.getElementById('bankTransferAmount');
        if (bankAmt) bankAmt.textContent = formatMoney(total);

        const activeMethod = document.querySelector('.payment-method-item.active');
        if (activeMethod && activeMethod.dataset.method === 'BankTransfer') {
            generateVietQr(total);
        }
    }

    function generateVietQr(totalAmount) {
        const qrImg = document.getElementById('vietqrImage');
        const transferContent = document.getElementById('bankTransferContent');
        if (!qrImg) return;

        // Nội dung ck mẫu: TS + thời gian
        const now = new Date();
        const tempOrderCode = 'TS' + now.getTime();
        if (transferContent) transferContent.textContent = tempOrderCode;

        const url = `https://img.vietqr.io/image/vietinbank-1028374829-compact.png?amount=${totalAmount}&addInfo=${tempOrderCode}&accountName=TECHSTYLE%20SHOP`;
        qrImg.src = url;
    }

    // Gọi API Đặt hàng (Checkout)
    function placeOrder() {
        const cart = getCart();
        if (!cart.length) {
            showToast('Giỏ hàng trống');
            return;
        }

        const name = (document.getElementById('checkoutName')?.value || '').trim();
        const phone = (document.getElementById('checkoutPhone')?.value || '').trim();

        // Thu thập địa chỉ phân cấp
        const provinceEl = document.getElementById('checkoutProvince');
        const districtEl = document.getElementById('checkoutDistrict');
        const wardEl = document.getElementById('checkoutWard');
        const street = (document.getElementById('checkoutStreet')?.value || '').trim();

        if (!name || !phone || !provinceEl.value || !districtEl.value || !wardEl.value || !street) {
            showToast('Vui lòng điền đầy đủ thông tin giao hàng');
            return;
        }

        const provinceText = provinceEl.options[provinceEl.selectedIndex].text;
        const districtText = districtEl.options[districtEl.selectedIndex].text;
        const wardText = wardEl.options[wardEl.selectedIndex].text;

        const fullAddress = `${street}, ${wardText}, ${districtText}, ${provinceText}`;

        // Thu thập phương thức thanh toán
        const activePaymentEl = document.querySelector('.payment-method-item.active');
        const paymentMethod = activePaymentEl ? activePaymentEl.dataset.method : 'COD';

        // Nếu là Thẻ tín dụng, validate thẻ
        if (paymentMethod === 'CreditCard') {
            const cardNo = (document.getElementById('cardNo')?.value || '').trim();
            const cardExpiry = (document.getElementById('cardExpiry')?.value || '').trim();
            const cardCvv = (document.getElementById('cardCvv')?.value || '').trim();

            if (!cardNo || !cardExpiry || !cardCvv) {
                showToast('Vui lòng nhập đầy đủ thông tin thẻ tín dụng');
                return;
            }
        }

        const orderData = {
            CustomerName: name,
            Phone: phone,
            Address: fullAddress,
            PaymentMethod: paymentMethod,
            CouponCode: appliedCouponCode,
            CartItems: cart.map(i => ({
                Id: i.id,
                Name: i.name,
                Price: i.price,
                ImageUrl: i.imageUrl,
                Qty: i.qty
            }))
        };

        // Gửi POST tạo đơn hàng
        fetch('/api/orders/create', {
            method: 'POST',
            headers: { 'Content-Type': 'application/json' },
            body: JSON.stringify(orderData)
        })
        .then(res => res.json())
        .then(data => {
            if (data.success) {
                // Lưu Order Number vào local storage để theo dõi
                addLocalOrderNumber(data.orderId);
                
                // Clear cart và reset voucher
                saveCart([]);
                appliedDiscount = 0;
                appliedCouponCode = "";

                showToast('Đặt hàng thành công!');
                setTimeout(function () {
                    window.location.href = '/Order/Detail/' + data.orderId;
                }, 800);
            } else {
                showToast(data.message || 'Đặt hàng thất bại');
            }
        })
        .catch(err => {
            console.error(err);
            showToast('Lỗi kết nối khi đặt hàng');
        });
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

        updateCheckoutTotals();

        // Ràng buộc sự kiện tăng/giảm/xóa
        list.querySelectorAll('.cart-qty-minus').forEach(btn => {
            btn.addEventListener('click', function () {
                const id = parseInt(btn.dataset.id, 10);
                const item = getCart().find(c => c.id === id);
                if (item) {
                    updateCartQty(id, item.qty - 1);
                    renderCartPage();
                }
            });
        });
        list.querySelectorAll('.cart-qty-plus').forEach(btn => {
            btn.addEventListener('click', function () {
                const id = parseInt(btn.dataset.id, 10);
                const item = getCart().find(c => c.id === id);
                if (item) {
                    updateCartQty(id, item.qty + 1);
                    renderCartPage();
                }
            });
        });
        list.querySelectorAll('.cart-line-remove').forEach(btn => {
            btn.addEventListener('click', function () {
                removeFromCart(parseInt(btn.dataset.id, 10));
                renderCartPage();
                showToast('Đã xóa khỏi giỏ');
            });
        });

        // Thiết lập dropdown địa chỉ
        initAddressDropdowns();

        // Thiết lập cổng thanh toán
        initPaymentMethodSelector();

        // Hiển thị gợi ý bán chéo (Cross-selling)
        renderCrossSelling(cart);
    }

    // Render gợi ý sản phẩm không có trong giỏ hàng
    function renderCrossSelling(cart) {
        const container = document.getElementById('crossSellingList');
        if (!container) return;

        // Lọc sản phẩm gợi ý mà chưa được thêm vào giỏ
        const cartIds = cart.map(i => i.id);
        const recommendations = SUGGESTED_PRODUCTS.filter(p => !cartIds.includes(p.id));

        if (!recommendations.length) {
            // Hiển thị các sản phẩm mặc định
            container.innerHTML = SUGGESTED_PRODUCTS.slice(0, 2).map(p => renderCrossItem(p)).join('');
        } else {
            container.innerHTML = recommendations.map(p => renderCrossItem(p)).join('');
        }

        container.querySelectorAll('.btn-add-cross').forEach(btn => {
            btn.addEventListener('click', function () {
                const id = parseInt(btn.dataset.id, 10);
                const prod = SUGGESTED_PRODUCTS.find(p => p.id === id);
                if (prod) {
                    addToCart(prod, 1);
                    renderCartPage();
                }
            });
        });
    }

    function renderCrossItem(p) {
        return `
            <div class="cross-selling-card">
                <img src="${escapeHtml(p.imageUrl)}" alt="" class="cross-selling-img" onerror="this.src='${PLACEHOLDER_IMG}'" />
                <a href="/Product/Display/${p.id}" class="cross-selling-name">${escapeHtml(p.name)}</a>
                <div class="cross-selling-price">${formatMoney(p.price)}</div>
                <button type="button" class="btn-premium btn-premium-primary btn-add-cross w-100" data-id="${p.id}">
                    <i class="bi bi-cart-plus"></i> Thêm vào giỏ
                </button>
            </div>
        `;
    }

    // Xử lý logic chọn địa chỉ phân cấp
    function initAddressDropdowns() {
        const provSelect = document.getElementById('checkoutProvince');
        const distSelect = document.getElementById('checkoutDistrict');
        const wardSelect = document.getElementById('checkoutWard');

        if (!provSelect) return;

        // Clear existing
        provSelect.innerHTML = '<option value="">Chọn Tỉnh/Thành phố</option>';
        Object.keys(PROVINCES_DATA).forEach(code => {
            provSelect.innerHTML += `<option value="${code}">${PROVINCES_DATA[code].name}</option>`;
        });

        provSelect.onchange = function () {
            distSelect.innerHTML = '<option value="">Chọn Quận/Huyện</option>';
            wardSelect.innerHTML = '<option value="">Chọn Phường/Xã</option>';
            distSelect.disabled = true;
            wardSelect.disabled = true;

            const provCode = provSelect.value;
            if (provCode && PROVINCES_DATA[provCode]) {
                const districts = PROVINCES_DATA[provCode].districts;
                Object.keys(districts).forEach(dCode => {
                    distSelect.innerHTML += `<option value="${dCode}">${districts[dCode].name}</option>`;
                });
                distSelect.disabled = false;
            }
        };

        distSelect.onchange = function () {
            wardSelect.innerHTML = '<option value="">Chọn Phường/Xã</option>';
            wardSelect.disabled = true;

            const provCode = provSelect.value;
            const distCode = distSelect.value;
            if (provCode && distCode && PROVINCES_DATA[provCode]?.districts[distCode]) {
                const wards = PROVINCES_DATA[provCode].districts[distCode].wards;
                wards.forEach(wName => {
                    wardSelect.innerHTML += `<option value="${wName}">${wName}</option>`;
                });
                wardSelect.disabled = false;
            }
        };
    }

    // Khởi tạo selector phương thức thanh toán
    function initPaymentMethodSelector() {
        const items = document.querySelectorAll('.payment-method-item');
        items.forEach(item => {
            item.addEventListener('click', function () {
                items.forEach(i => i.classList.remove('active'));
                item.classList.add('active');

                const method = item.dataset.method;
                
                // Ẩn toàn bộ chi tiết thanh toán trước
                document.getElementById('creditCardDetails')?.classList.add('d-none');
                document.getElementById('ewalletDetails')?.classList.add('d-none');
                document.getElementById('bankTransferDetails')?.classList.add('d-none');

                // Hiển thị chi tiết tương ứng
                if (method === 'CreditCard') {
                    document.getElementById('creditCardDetails')?.classList.remove('d-none');
                } else if (method === 'EWallet') {
                    document.getElementById('ewalletDetails')?.classList.remove('d-none');
                } else if (method === 'BankTransfer') {
                    document.getElementById('bankTransferDetails')?.classList.remove('d-none');
                    const cart = getCart();
                    const sub = cartSubtotal(cart);
                    const total = Math.max(0, sub - appliedDiscount);
                    generateVietQr(total);
                }
            });
        });
    }

    // Gọi API Lấy danh sách Đơn hàng
    function renderOrdersPage(filter) {
        filter = filter || 'all';
        const empty = document.getElementById('ordersEmpty');
        const list = document.getElementById('ordersList');
        if (!list) return;

        const localNumbers = getLocalOrderNumbers();

        // Gửi POST tới API để đồng bộ và tải đơn hàng
        fetch('/api/orders/list', {
            method: 'POST',
            headers: { 'Content-Type': 'application/json' },
            body: JSON.stringify({ OrderNumbers: localNumbers })
        })
        .then(res => res.json())
        .then(data => {
            if (!data.success) {
                list.innerHTML = `<p class="text-danger text-center">Lỗi tải dữ liệu đơn hàng.</p>`;
                return;
            }

            let orders = data.orders || [];
            if (filter !== 'all') {
                orders = orders.filter(o => o.status === filter);
            }

            // Hiển thị thẻ tích lũy điểm thưởng nếu có
            renderLoyaltyHeader(data.points, data.membershipTier, data.totalSpent);



            if (!orders.length) {
                empty?.classList.remove('d-none');
                list.innerHTML = '';
                return;
            }

            empty?.classList.add('d-none');
            list.innerHTML = orders.map(order => {
                const items = order.items || [];
                const itemCount = items.reduce((s, i) => s + i.qty, 0);
                const displayItems = items.slice(0, 3);
                const hasMore = items.length > 3;
                return `
                    <div class="order-card text-decoration-none" style="display: block; cursor: pointer;" onclick="if(!event.target.closest('button')) window.location.href='/Order/Detail/${order.id}'">
                        <div class="order-card-header">
                            <span class="order-card-id"><i class="bi bi-receipt"></i> ${escapeHtml(order.id)}</span>
                            <div class="d-flex align-items-center gap-2">
                                <span class="order-status-badge ${STATUS_CLASS[order.status] || ''}">${STATUS_LABELS[order.status] || order.status}</span>
                                <button type="button" class="btn-premium btn-premium-secondary btn-sm btn-reorder" data-id="${order.id}">
                                    <i class="bi bi-arrow-repeat"></i> Đặt lại
                                </button>
                            </div>
                        </div>
                        <div class="order-card-body">
                            <div class="order-items-preview">
                                ${displayItems.map(item => `
                                    <img src="${escapeHtml(item.imageUrl)}" alt="" class="order-card-img-sm" onerror="this.src='${PLACEHOLDER_IMG}'" />
                                `).join('')}
                                ${hasMore ? `<div class="order-more-badge">+${items.length - 3}</div>` : ''}
                            </div>
                            <div>
                                <div class="order-card-meta">${itemCount} sản phẩm · ${formatDate(order.createdAt)}</div>
                                <div class="order-card-total">${formatMoney(order.total)}</div>
                            </div>
                        </div>
                        <div class="order-card-footer d-flex justify-content-between align-items-center">
                            <span class="text-muted small">Phương thức: ${escapeHtml(order.paymentMethod)}</span>
                            <span class="text-primary font-weight-bold" style="font-size:13px;">Xem chi tiết <i class="bi bi-chevron-right"></i></span>
                        </div>
                    </div>
                `;
            }).join('');

            // Sự kiện Đặt lại (Re-order)
            list.querySelectorAll('.btn-reorder').forEach(btn => {
                btn.addEventListener('click', function (e) {
                    e.preventDefault();
                    e.stopPropagation();
                    const orderId = btn.dataset.id;
                    reorderItems(orderId);
                });
            });
        })
        .catch(err => {
            console.error(err);
            list.innerHTML = `<p class="text-danger text-center">Lỗi kết nối máy chủ.</p>`;
        });
    }

    // Hiển thị khu vực Hạng thành viên & Điểm thưởng tích lũy
    function renderLoyaltyHeader(points, tier, totalSpent) {
        // Kiểm tra xem đã có phần tử loyalty card chưa, nếu chưa thì chèn vào đầu
        let card = document.getElementById('loyaltyStatusCard');
        const toolbar = document.querySelector('.page-toolbar');
        if (!toolbar) return;

        if (!card) {
            card = document.createElement('div');
            card.id = 'loyaltyStatusCard';
            toolbar.after(card);
        }

        // Tùy chỉnh màu sắc huy hiệu hạng thành viên
        let tierColor = "#0066cc";
        let tierIcon = "bi-award";
        if (tier.includes("Kim Cương")) {
            tierColor = "#ff007f";
            tierIcon = "bi-gem";
        } else if (tier.includes("Vàng")) {
            tierColor = "#ffd700";
            tierIcon = "bi-star-fill";
        }

        card.className = "glass-panel mb-4 p-3 text-white";
        card.innerHTML = `
            <div class="d-flex flex-column flex-md-row justify-content-between align-items-md-center gap-3">
                <div class="d-flex align-items-center gap-3">
                    <div class="p-3 rounded-circle d-flex align-items-center justify-content-center" style="background: rgba(255,255,255,0.05); border: 1px solid rgba(255,255,255,0.1); width: 60px; height: 60px;">
                        <i class="bi ${tierIcon}" style="color: ${tierColor}; font-size: 28px;"></i>
                    </div>
                    <div>
                        <h4 class="mb-0 font-weight-bold" style="color: ${tierColor}; font-size: 18px;">${escapeHtml(tier)}</h4>
                        <p class="mb-0 text-muted small">Cấp hạng thành viên của bạn</p>
                    </div>
                </div>
                <div class="d-flex justify-content-between justify-content-md-end align-items-center gap-4 border-top border-md-top-0 pt-2 pt-md-0" style="border-color: rgba(255,255,255,0.05) !important;">
                    <div class="text-md-end">
                        <div class="small text-muted">Điểm tích lũy</div>
                        <div class="h3 mb-0 font-weight-bold text-primary">${points} <span class="small font-weight-normal text-muted" style="font-size:13px;">điểm</span></div>
                    </div>
                    <div class="text-md-end border-start ps-4" style="border-color: rgba(255,255,255,0.1) !important;">
                        <div class="small text-muted">Tổng chi tiêu đã giao</div>
                        <div class="h5 mb-0 font-weight-bold text-success">${formatMoney(totalSpent)}</div>
                    </div>
                </div>
            </div>
        `;
    }

    // Đặt lại đơn hàng cũ: tải các sản phẩm cũ đưa vào giỏ hàng
    function reorderItems(orderId) {
        fetch('/api/orders/reorder/' + orderId, { method: 'POST' })
        .then(res => res.json())
        .then(data => {
            if (data.success) {
                const cart = getCart();
                data.items.forEach(item => {
                    const existing = cart.find(c => c.id === item.Id);
                    if (existing) {
                        existing.qty += item.Qty;
                    } else {
                        cart.push({
                            id: item.Id,
                            name: item.Name,
                            price: item.Price,
                            imageUrl: item.ImageUrl,
                            qty: item.Qty
                        });
                    }
                });
                saveCart(cart);
                showToast('Đã thêm sản phẩm cũ vào giỏ hàng');
                setTimeout(() => {
                    window.location.href = '/Cart';
                }, 600);
            } else {
                showToast(data.message || 'Lỗi đặt lại đơn hàng');
            }
        })
        .catch(err => {
            console.error(err);
            showToast('Lỗi kết nối máy chủ');
        });
    }

    // Đồng bộ Timeline theo trạng thái
    function buildTimeline(status) {
        const steps = [
            { key: 'confirmed', icon: 'bi-check-circle', label: 'Đã xác nhận' },
            { key: 'shipped', icon: 'bi-box-seam', label: 'Đã gửi hàng' },
            { key: 'shipping', icon: 'bi-truck', label: 'Đang vận chuyển' },
            { key: 'delivered', icon: 'bi-house-check', label: 'Đã giao' }
        ];

        const order = ['pending', 'confirmed', 'shipped', 'shipping', 'delivered'];
        const cancelled = status === 'cancelled';
        let activeIdx = order.indexOf(status);
        if (cancelled) activeIdx = -1;

        // Bỏ qua trạng thái pending ở timeline vì timeline bắt đầu từ Confirmed (Đã xác nhận)
        // Nếu là pending thì chỉ hiển thị nút chờ xác nhận
        return steps.map((step, idx) => {
            // idx + 1 do Confirmed nằm ở vị trí số 1 trong mảng order
            const stepPos = idx + 1;
            let cls = 'timeline-step';
            
            if (cancelled) {
                cls += ' timeline-cancelled';
            } else if (activeIdx >= stepPos) {
                if (activeIdx === stepPos) {
                    cls += ' timeline-active';
                } else {
                    cls += ' timeline-done';
                }
            }

            return `
                <div class="${cls}">
                    <div class="timeline-icon"><i class="bi ${step.icon}"></i></div>
                    <div class="timeline-label">${step.label}</div>
                </div>
            `;
        }).join('');
    }

    // Gọi API hiển thị Chi tiết đơn hàng
    function renderOrderDetail(orderId) {
        const notFound = document.getElementById('orderNotFound');
        const content = document.getElementById('orderDetailContent');

        if (!orderId) {
            notFound?.classList.remove('d-none');
            content?.classList.add('d-none');
            return;
        }

        fetch('/api/orders/detail/' + orderId)
        .then(res => {
            if (!res.ok) throw new Error();
            return res.json();
        })
        .then(order => {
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
                    timeline.innerHTML = '<div class="order-cancelled-msg mb-4 text-center text-danger"><i class="bi bi-x-circle-fill"></i> Đơn hàng đã bị hủy</div>' + buildTimeline('cancelled');
                } else if (order.status === 'pending') {
                    timeline.innerHTML = '<div class="order-pending-msg mb-4 text-center text-warning"><i class="bi bi-hourglass-split"></i> Đơn hàng đang chờ xác nhận từ người bán</div>' + buildTimeline('pending');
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
                let discountText = "0₫";
                if (order.discount > 0) {
                    discountText = `-${formatMoney(order.discount)} (${escapeHtml(order.couponCode)})`;
                }

                let pMethodLabel = "COD (Tiền mặt khi nhận hàng)";
                if (order.paymentMethod === "CreditCard") pMethodLabel = "Thẻ tín dụng / Thẻ ghi nợ";
                else if (order.paymentMethod === "EWallet") pMethodLabel = "Ví điện tử (MoMo)";
                else if (order.paymentMethod === "BankTransfer") pMethodLabel = "Chuyển khoản ngân hàng";

                shipping.innerHTML = `
                    <p class="mb-2"><strong>Người nhận:</strong> ${escapeHtml(order.customerName)}</p>
                    <p class="mb-2"><strong>Điện thoại:</strong> ${escapeHtml(order.customerPhone)}</p>
                    <p class="mb-2"><strong>Địa chỉ:</strong> ${escapeHtml(order.customerAddress)}</p>
                    <hr style="border-color: rgba(255,255,255,0.05)" />
                    <p class="mb-2"><strong>Tạm tính:</strong> ${formatMoney(order.subtotal)}</p>
                    <p class="mb-2"><strong>Giảm giá:</strong> <span class="text-danger">${discountText}</span></p>
                    <p class="mb-2"><strong>Phí vận chuyển:</strong> <span class="text-success">Miễn phí</span></p>
                    <p class="mb-2"><strong>Thanh toán:</strong> ${pMethodLabel}</p>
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
                        
                        fetch('/api/orders/cancel/' + orderId, { method: 'POST' })
                        .then(res => res.json())
                        .then(d => {
                            if (d.success) {
                                showToast('Đơn hàng đã được hủy');
                                renderOrderDetail(orderId);
                            } else {
                                showToast(d.message || 'Lỗi hủy đơn hàng');
                            }
                        })
                        .catch(err => {
                            console.error(err);
                            showToast('Lỗi khi gửi yêu cầu hủy đơn');
                        });
                    });
                } else if (order.status === 'cancelled') {
                    actions.innerHTML = '<span class="text-muted small"><i class="bi bi-info-circle"></i> Đơn hàng này đã bị hủy.</span>';
                } else {
                    actions.innerHTML = '<span class="text-muted small"><i class="bi bi-info-circle"></i> Liên hệ 1900 xxxx nếu cần hỗ trợ vận chuyển.</span>';
                }
            }
        })
        .catch(() => {
            notFound?.classList.remove('d-none');
            content?.classList.add('d-none');
        });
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
        applyCoupon: applyCoupon,
        getCart: getCart,
        addToCart: addToCart
    };

    document.addEventListener('DOMContentLoaded', bindGlobal);
})();

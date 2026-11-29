// =========================================================================
// GRAND HORIZON HOTEL - CHẾ ĐỘ SÁNG/TỐI & ĐIỀU KHIỂN THANH BÊN TRÁI (SIDEBAR)
// =========================================================================

(function () {
    const THEME_KEY = 'gh-theme';
    const SIDEBAR_COLLAPSE_KEY = 'gh-sidebar-collapsed';
    const SIDEBAR_GROUPS_KEY = 'gh-sidebar-groups';

    // Chuẩn hóa tiếng Việt không dấu để tìm kiếm nhanh chức năng trong Sidebar
    function normalizeVi(str) {
        return String(str || '')
            .toLowerCase()
            .normalize('NFD')
            .replace(/[\u0300-\u036f]/g, '')
            .replace(/đ/g, 'd')
            .trim();
    }

    function applyTheme(theme) {
        const normalized = (theme === 'dark') ? 'dark' : 'light';
        document.documentElement.setAttribute('data-bs-theme', normalized);
        try { localStorage.setItem(THEME_KEY, normalized); } catch (e) { }

        // Đồng bộ tất cả icon Mặt trăng/Mặt trời & nút gạt Dark Mode trên toàn trang
        document.querySelectorAll('[data-gh-theme-icon]').forEach(icon => {
            icon.className = normalized === 'dark'
                ? 'bi bi-sun-fill text-warning'
                : 'bi bi-moon-stars-fill';
        });

        document.querySelectorAll('[data-gh-theme-label]').forEach(lbl => {
            lbl.textContent = normalized === 'dark' ? 'Chế độ Sáng' : 'Chế độ Tối';
        });

        document.querySelectorAll('[data-gh-theme-switch]').forEach(chk => {
            chk.checked = (normalized === 'dark');
        });

        window.dispatchEvent(new CustomEvent('gh-theme-changed', { detail: { theme: normalized } }));
    }

    window.ghSetTheme = function (theme) {
        applyTheme(theme);
    };

    window.ghToggleTheme = function () {
        const current = document.documentElement.getAttribute('data-bs-theme') || 'light';
        applyTheme(current === 'dark' ? 'light' : 'dark');
    };

    window.ghToggleSidebar = function () {
        if (window.innerWidth < 992) {
            document.body.classList.toggle('gh-sidebar-mobile-open');
        } else {
            const collapsed = document.body.classList.toggle('gh-sidebar-collapsed');
            try { localStorage.setItem(SIDEBAR_COLLAPSE_KEY, collapsed ? 'true' : 'false'); } catch (e) { }
        }
    };

    window.ghToggleSidebarCollapsePref = function (collapsed) {
        const isCol = !!collapsed;
        document.body.classList.toggle('gh-sidebar-collapsed', isCol);
        try { localStorage.setItem(SIDEBAR_COLLAPSE_KEY, isCol ? 'true' : 'false'); } catch (e) { }
    };

    window.ghCloseMobileSidebar = function () {
        document.body.classList.remove('gh-sidebar-mobile-open');
    };

    function loadGroupState() {
        try {
            return JSON.parse(localStorage.getItem(SIDEBAR_GROUPS_KEY) || '{}') || {};
        } catch (e) {
            return {};
        }
    }

    function saveGroupState(state) {
        try { localStorage.setItem(SIDEBAR_GROUPS_KEY, JSON.stringify(state)); } catch (e) { }
    }

    window.ghToggleNavGroup = function (groupId) {
        const el = document.querySelector(`.gh-nav-group[data-group-id="${groupId}"]`);
        if (!el) return;
        const collapsed = el.classList.toggle('is-collapsed');
        const state = loadGroupState();
        state[groupId] = collapsed ? 'collapsed' : 'open';
        saveGroupState(state);
    };

    window.ghFilterSidebarMenu = function (query) {
        const q = normalizeVi(query);
        const groups = document.querySelectorAll('#ghSidebarNav .gh-nav-group');
        const emptyMsg = document.getElementById('ghSidebarSearchEmpty');
        let totalVisible = 0;

        groups.forEach(group => {
            const items = group.querySelectorAll('.gh-nav-item');
            let groupMatches = 0;

            items.forEach(li => {
                const text = normalizeVi(li.getAttribute('data-search-text') || li.textContent);
                const matched = (!q || text.includes(q));
                li.style.display = matched ? '' : 'none';
                if (matched) {
                    groupMatches++;
                    totalVisible++;
                }
            });

            if (groupMatches === 0) {
                group.style.display = 'none';
            } else {
                group.style.display = '';
                if (q) {
                    group.classList.remove('is-collapsed');
                }
            }
        });

        if (!q) {
            // Khôi phục lại trạng thái đóng/mở nhóm khi người dùng xóa ô tìm kiếm
            restoreSidebarGroupStates();
        }

        if (emptyMsg) {
            emptyMsg.style.display = (q && totalVisible === 0) ? 'block' : 'none';
        }
    };

    function restoreSidebarGroupStates() {
        const saved = loadGroupState();
        const groups = document.querySelectorAll('#ghSidebarNav .gh-nav-group');
        const hasManyGroups = groups.length > 3;

        groups.forEach(group => {
            const gid = group.getAttribute('data-group-id');
            const hasActive = group.getAttribute('data-has-active') === 'true';

            if (hasActive) {
                // Luôn mở nhóm đang chứa trang hiện tại để dễ định vị
                group.classList.remove('is-collapsed');
            } else if (gid && saved[gid]) {
                group.classList.toggle('is-collapsed', saved[gid] === 'collapsed');
            } else if (hasManyGroups) {
                // Chức vụ nhiều nhóm (Quản lý/Giám đốc): mặc định mở nhóm đầu & nhóm active, gọn các nhóm còn lại
                const isDefaultOpen = group.getAttribute('data-default-open') === 'true';
                group.classList.toggle('is-collapsed', !isDefaultOpen);
            } else {
                group.classList.remove('is-collapsed');
            }
        });
    }

    document.addEventListener('DOMContentLoaded', function () {
        // 1. Áp dụng trạng thái Sáng/Tối đồng bộ cho các nút điều khiển
        const savedTheme = localStorage.getItem(THEME_KEY) || 'light';
        applyTheme(savedTheme);

        // 2. Khôi phục trạng thái thu gọn sidebar trên màn hình Desktop
        if (document.body.classList.contains('gh-has-sidebar') && window.innerWidth >= 992) {
            if (localStorage.getItem(SIDEBAR_COLLAPSE_KEY) === 'true') {
                document.body.classList.add('gh-sidebar-collapsed');
            }
        }

        // 3. Khôi phục trạng thái mở/đóng từng nhóm chức năng trong Sidebar
        restoreSidebarGroupStates();

        // 4. Đóng drawer khi nhấn ESC trên mobile
        document.addEventListener('keydown', function (e) {
            if (e.key === 'Escape') {
                window.ghCloseMobileSidebar();
            }
        });

        // 5. Khởi chạy Chuông thông báo toàn hệ thống cho mọi tài khoản đã đăng nhập
        if (document.getElementById('ghGlobalNotifBtn')) {
            window.ghLoadGlobalNotifications();
            setInterval(function () {
                if (!document.hidden) {
                    window.ghLoadGlobalNotifications();
                }
            }, 25000);
        }
    });

    // =========================================================================
    // CHUÔNG THÔNG BÁO TOÀN HỆ THỐNG (ĐÁNH DẤU ĐÃ ĐỌC + HIỆU ỨNG CHƯA ĐỌC / ĐÃ ĐỌC)
    // =========================================================================
    let ghLastNotifItems = [];

    function ghEscHtml(s) {
        return String(s || '').replace(/[&<>"']/g, m => ({ '&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;', "'": '&#39;' }[m]));
    }

    function ghNotifAntiForgeryToken() {
        const inp = document.querySelector('#ghGlobalNotifTokenForm input[name="__RequestVerificationToken"]');
        return inp ? inp.value : '';
    }

    function ghNotifStorageKey() {
        const btn = document.getElementById('ghGlobalNotifBtn');
        const userKey = btn ? (btn.getAttribute('data-user-key') || 'default') : 'default';
        return 'gh-notif-read-' + userKey.toLowerCase();
    }

    function ghGetReadSet() {
        try {
            const arr = JSON.parse(localStorage.getItem(ghNotifStorageKey()) || '[]');
            return new Set(Array.isArray(arr) ? arr : []);
        } catch (e) {
            return new Set();
        }
    }

    function ghSaveReadSet(readSet) {
        try {
            const arr = Array.from(readSet).slice(-150);
            localStorage.setItem(ghNotifStorageKey(), JSON.stringify(arr));
        } catch (e) { }
    }

    function ghRenderNotifications(items) {
        const listEl = document.getElementById('ghGlobalNotifList');
        const badgeEl = document.getElementById('ghGlobalNotifBadge');
        const headerCountEl = document.getElementById('ghGlobalNotifHeaderCount');
        const markAllBtn = document.getElementById('ghMarkAllReadBtn');
        const bellIcon = document.getElementById('ghGlobalNotifBellIcon');
        if (!listEl) return;

        const readSet = ghGetReadSet();
        const unreadItems = items.filter(it => !readSet.has(it.id));
        const unreadCount = unreadItems.length;

        // Chỉ hiển thị số trên dòng "Thông báo" & huy hiệu đỏ trên chuông khi CÒN thông báo chưa đọc
        if (headerCountEl) {
            if (unreadCount > 0) {
                headerCountEl.textContent = String(unreadCount);
                headerCountEl.style.display = 'inline-block';
            } else {
                headerCountEl.style.display = 'none';
            }
        }

        if (badgeEl) {
            if (unreadCount > 0) {
                badgeEl.textContent = unreadCount > 99 ? '99+' : String(unreadCount);
                badgeEl.style.display = 'inline-block';
            } else {
                badgeEl.style.display = 'none';
            }
        }

        if (markAllBtn) {
            markAllBtn.style.display = unreadCount > 0 ? 'inline-block' : 'none';
        }

        if (bellIcon) {
            bellIcon.classList.toggle('gh-bell-ring', unreadCount > 0);
        }

        if (items.length === 0) {
            listEl.innerHTML = '<div class="text-center text-muted small py-4 px-3"><i class="bi bi-bell-slash d-block fs-4 mb-1 opacity-50"></i>Hiện chưa có thông báo mới nào.</div>';
            return;
        }

        const colorClassMap = {
            danger: 'bg-danger bg-opacity-10 text-danger',
            warning: 'bg-warning bg-opacity-10 text-warning',
            success: 'bg-success bg-opacity-10 text-success',
            info: 'bg-info bg-opacity-10 text-info',
            primary: 'bg-primary bg-opacity-10 text-primary'
        };

        // Đẩy thông báo chưa đọc lên trước, đã đọc xuống dưới
        const sorted = [...items].sort((a, b) => {
            const aRead = readSet.has(a.id) ? 1 : 0;
            const bRead = readSet.has(b.id) ? 1 : 0;
            return aRead - bRead;
        });

        listEl.innerHTML = sorted.map(it => {
            const isRead = readSet.has(it.id);
            const stateCls = isRead ? 'is-read' : 'is-unread';
            const iconCls = colorClassMap[it.color] || colorClassMap.primary;
            const statusIndicator = isRead
                ? '<span class="text-muted ms-1" style="font-size:0.68rem;"><i class="bi bi-check2-all text-success"></i> Đã đọc</span>'
                : '<span class="gh-notif-unread-dot ms-1" title="Chưa đọc"></span>';

            let extraActions = '';
            if (it.actionType === 'duyet_don' && it.donId) {
                extraActions = `
                    <div class="d-flex flex-wrap align-items-center gap-2 mt-2" onclick="event.stopPropagation();">
                        <button type="button" class="btn btn-success btn-sm py-0 px-2 fw-semibold" style="font-size:0.74rem;" onclick="ghNotifDuyetDon(${it.donId}, 'Approve')">
                            <i class="bi bi-check-lg me-1"></i>Phê duyệt
                        </button>
                        <button type="button" class="btn btn-outline-danger btn-sm py-0 px-2 fw-semibold" style="font-size:0.74rem;" onclick="ghNotifDuyetDon(${it.donId}, 'Reject')">
                            <i class="bi bi-x-lg me-1"></i>Từ chối
                        </button>
                        ${!isRead ? `<button type="button" class="gh-notif-mark-btn ms-auto" onclick="ghMarkOneNotificationRead('${ghEscHtml(it.id)}', ${it.donId || 0}, '')"><i class="bi bi-check2 me-1"></i>Đánh dấu đã đọc</button>` : ''}
                    </div>`;
            } else if (!isRead) {
                extraActions = `
                    <div class="d-flex justify-content-end mt-2" onclick="event.stopPropagation();">
                        <button type="button" class="gh-notif-mark-btn" onclick="ghMarkOneNotificationRead('${ghEscHtml(it.id)}', ${it.actionType === 'mark_don_read' ? (it.donId || 0) : 0}, '${ghEscHtml(it.actionType)}')">
                            <i class="bi bi-check2 me-1"></i>Đánh dấu đã đọc
                        </button>
                    </div>`;
            }

            const safeId = ghEscHtml(it.id);
            const safeUrl = ghEscHtml(it.url || '#');
            const safeAct = ghEscHtml(it.actionType || '');
            const donIdVal = it.donId || 0;

            return `
                <div class="gh-notif-item ${stateCls}" onclick="ghOpenNotificationItem('${safeId}', '${safeUrl}', '${safeAct}', ${donIdVal})">
                    <div class="gh-notif-icon ${iconCls}">
                        <i class="bi ${ghEscHtml(it.icon)}"></i>
                    </div>
                    <div class="flex-grow-1 min-w-0">
                        <div class="d-flex justify-content-between align-items-center gap-2 mb-1">
                            <span class="text-uppercase fw-bold text-muted text-truncate d-inline-flex align-items-center" style="font-size:0.66rem; letter-spacing:0.04em;">
                                ${ghEscHtml(it.category)} ${statusIndicator}
                            </span>
                            <span class="text-muted text-nowrap" style="font-size:0.68rem;">${ghEscHtml(it.timeText)}</span>
                        </div>
                        <div class="gh-notif-title small lh-sm mb-1">${ghEscHtml(it.title)}</div>
                        <div class="text-muted" style="font-size:0.76rem; line-height:1.35;">${ghEscHtml(it.detail)}</div>
                        ${extraActions}
                    </div>
                </div>`;
        }).join('');
    }

    window.ghLoadGlobalNotifications = async function () {
        try {
            const res = await fetch('/Shared/ThongBaoApi?handler=DanhSach', { cache: 'no-store' });
            if (!res.ok) return;
            const data = await res.json();
            if (!data || !data.success) return;

            ghLastNotifItems = data.items || [];
            ghRenderNotifications(ghLastNotifItems);
        } catch (e) { }
    };

    window.ghMarkOneNotificationRead = async function (notifId, donId, actionType) {
        const readSet = ghGetReadSet();
        readSet.add(notifId);
        ghSaveReadSet(readSet);
        ghRenderNotifications(ghLastNotifItems);

        if (actionType === 'mark_don_read' && donId > 0) {
            try {
                const body = new URLSearchParams();
                body.append('donId', String(donId));
                await fetch('/Shared/ThongBaoApi?handler=DanhDauDaDocDonNghi', {
                    method: 'POST',
                    headers: {
                        'Content-Type': 'application/x-www-form-urlencoded',
                        'RequestVerificationToken': ghNotifAntiForgeryToken()
                    },
                    body: body.toString()
                });
            } catch (e) { }
        }
    };

    window.ghMarkAllNotificationsRead = async function () {
        const readSet = ghGetReadSet();
        const donIdsToSync = [];

        ghLastNotifItems.forEach(it => {
            readSet.add(it.id);
            if (it.actionType === 'mark_don_read' && it.donId) {
                donIdsToSync.push(it.donId);
            }
        });

        ghSaveReadSet(readSet);
        ghRenderNotifications(ghLastNotifItems);

        for (const donId of donIdsToSync) {
            try {
                const body = new URLSearchParams();
                body.append('donId', String(donId));
                await fetch('/Shared/ThongBaoApi?handler=DanhDauDaDocDonNghi', {
                    method: 'POST',
                    headers: {
                        'Content-Type': 'application/x-www-form-urlencoded',
                        'RequestVerificationToken': ghNotifAntiForgeryToken()
                    },
                    body: body.toString()
                });
            } catch (e) { }
        }
    };

    window.ghOpenNotificationItem = async function (notifId, url, actionType, donId) {
        await window.ghMarkOneNotificationRead(notifId, donId, actionType);

        if (actionType === 'open_chat') {
            if (window.toggleGhChatWidget) window.toggleGhChatWidget(true);
            return;
        }
        if (url && url !== '#') {
            window.location.href = url;
        }
    };

    window.ghNotifDuyetDon = async function (donId, actionType) {
        try {
            const body = new URLSearchParams();
            body.append('donId', String(donId));
            body.append('actionType', actionType);

            const res = await fetch('/Shared/ThongBaoApi?handler=DuyetDonNghi', {
                method: 'POST',
                headers: {
                    'Content-Type': 'application/x-www-form-urlencoded',
                    'RequestVerificationToken': ghNotifAntiForgeryToken()
                },
                body: body.toString()
            });
            const data = await res.json();
            if (data && data.success) {
                await window.ghLoadGlobalNotifications();
                if (window.location.pathname.toLowerCase().includes('quanlylichcanhan')) {
                    window.location.reload();
                }
            } else if (data && data.message) {
                alert(data.message);
            }
        } catch (e) { }
    };
})();

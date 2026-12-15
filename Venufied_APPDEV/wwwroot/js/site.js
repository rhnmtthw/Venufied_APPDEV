// @ts-nocheck
document.addEventListener('DOMContentLoaded', function () {
    const badge = document.getElementById('notifBadge');
    const list = document.getElementById('notifList');
    const markAllBtn = document.getElementById('markAllReadBtn');

    // Exit quietly on pages where the user is logged out (no bell in navbar)
    if (!badge || !list || !markAllBtn) {
        return;
    }

    function escapeHtml(text) {
        const div = document.createElement('div');
        div.textContent = text ?? '';
        return div.innerHTML;
    }

    async function loadNotifications() {
        if (!badge || !list) return;

        try {
            const res = await fetch('/Notifications/GetLatest');
            if (!res.ok) return;
            const data = await res.json();

            if (data.unreadCount > 0) {
                badge.textContent = String(data.unreadCount);
                badge.classList.remove('d-none');
            } else {
                badge.classList.add('d-none');
            }

            if (!data.items || data.items.length === 0) {
                list.innerHTML = '<div class="p-3 text-center text-muted small">No notifications yet.</div>';
                return;
            }

            list.innerHTML = data.items.map(n => `
                <a href="${n.linkUrl || '#'}"
                   data-id="${n.id}"
                   data-read="${n.isRead}"
                   class="list-group-item list-group-item-action notif-item ${n.isRead ? '' : 'bg-light fw-semibold'}">
                    <div class="d-flex justify-content-between">
                        <span class="small">${escapeHtml(n.title)}</span>
                        ${n.isRead ? '' : '<span class="badge bg-primary rounded-pill">New</span>'}
                    </div>
                    <div class="small text-muted text-wrap">${escapeHtml(n.message)}</div>
                </a>
            `).join('');

            document.querySelectorAll('.notif-item').forEach(item => {
                item.addEventListener('click', async function (e) {
                    const id = item.getAttribute('data-id');
                    const isRead = item.getAttribute('data-read') === 'true';
                    const targetUrl = item.getAttribute('href');

                    if (!isRead) {
                        e.preventDefault();
                        await fetch(`/Notifications/MarkAsRead?id=${id}`, { method: 'POST' });
                        if (targetUrl && targetUrl !== '#') {
                            window.location.href = targetUrl;
                        } else {
                            loadNotifications();
                        }
                    }
                });
            });
        } catch (err) {
            console.error('Failed to load notifications', err);
        }
    }

    markAllBtn.addEventListener('click', async function (e) {
        e.stopPropagation();
        await fetch('/Notifications/MarkAllAsRead', { method: 'POST' });
        loadNotifications();
    });

    loadNotifications();
});
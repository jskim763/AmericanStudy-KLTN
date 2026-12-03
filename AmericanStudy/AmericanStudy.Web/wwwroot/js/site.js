// G3a: sidebar presentation only. No changes to business form submission.
(function () {
    'use strict';
    document.addEventListener('DOMContentLoaded', function () {
        var body = document.body;
        if (!body || !body.classList.contains('as-shell')) return;
        var toggle = document.getElementById('as-sidebar-toggle');
        var backdrop = document.getElementById('as-sidebar-backdrop');
        var navGroups = Array.prototype.slice.call(document.querySelectorAll('.as-nav-group'));
        var key = 'american-study-sidebar-collapsed';
        var mobile = window.matchMedia('(max-width: 991.98px)');

        function syncButton() {
            if (!toggle) return;
            var isOpen = mobile.matches
                ? body.classList.contains('as-mobile-open')
                : !body.classList.contains('as-is-collapsed');
            toggle.setAttribute('aria-expanded', String(isOpen));
            toggle.setAttribute('aria-label', isOpen ? 'Thu gọn hoặc đóng menu' : 'Mở menu');
        }

        function setCollapsed(value) {
            body.classList.toggle('as-is-collapsed', !!value);
            navGroups.forEach(function (group) {
                if (value) group.open = true;
                else if (!group.querySelector('.as-active')) group.open = false;
            });
            syncButton();
        }
        try { setCollapsed(window.localStorage.getItem(key) === '1'); }
        catch (_) { syncButton(); }

        if (toggle) toggle.addEventListener('click', function () {
            if (mobile.matches) {
                body.classList.toggle('as-mobile-open');
            } else {
                var next = !body.classList.contains('as-is-collapsed');
                setCollapsed(next);
                try { window.localStorage.setItem(key, next ? '1' : '0'); }
                catch (_) { /* Storage can be disabled without breaking navigation. */ }
            }
            syncButton();
        });
        if (backdrop) backdrop.addEventListener('click', function () {
            body.classList.remove('as-mobile-open');
            syncButton();
        });
        navGroups.forEach(function (group) {
            group.addEventListener('toggle', function () {
                if (!group.open || body.classList.contains('as-is-collapsed')) return;
                navGroups.forEach(function (other) {
                    if (other !== group) other.open = false;
                });
            });
        });
        document.querySelectorAll('.as-nav-link').forEach(function (link) {
            link.addEventListener('click', function () {
                body.classList.remove('as-mobile-open');
                syncButton();
            });
        });
        if (typeof mobile.addEventListener === 'function') {
            mobile.addEventListener('change', function () {
                body.classList.remove('as-mobile-open');
                syncButton();
            });
        } else if (typeof mobile.addListener === 'function') {
            mobile.addListener(function () {
                body.classList.remove('as-mobile-open');
                syncButton();
            });
        }
    });
})();

/*
 * Project : MCA-ASTRO / MX-Astro
 * File    : mx_astro_bridge.js
 * Version : 01.01.026
 * Purpose : Connects active MCA-ASTRO browser tab to local Logitech MX Creative Keypad plugin via WebSocket.
 */
(function () {
    'use strict';

    var isPopupWindow = window.location.search.indexOf('popup=1') !== -1;

    var BRIDGE_URL = 'ws://127.0.0.1:58765/ws';
    var RECONNECT_MS = 15000;
    var socket = null;
    var reconnectTimer = null;

    function getCurrentSection() {
        var meta = document.querySelector('meta[name="mx-astro-section"]');
        return meta ? (meta.getAttribute('content') || '') : '';
    }

    function sendSection() {
        if (!socket || socket.readyState !== WebSocket.OPEN) {
            return;
        }
        var hasZoom = !!(document.getElementById('zoomSlider') || document.getElementById('localChartZoomSlider'));
        socket.send(JSON.stringify({ type: 'zoomReady', ready: hasZoom, isPopup: isPopupWindow }));
        if (isPopupWindow) {
            return;
        }
        if (!document.hidden) {
            socket.send(JSON.stringify({ type: 'activeTab' }));
        }
        var section = getCurrentSection();
        if (section) {
            socket.send(JSON.stringify({ type: 'section', section: section }));
        }
    }

    window.addEventListener('focus', function () {
        if (!isPopupWindow && socket && socket.readyState === WebSocket.OPEN) {
            socket.send(JSON.stringify({ type: 'activeTab' }));
        }
    });

    function applyZoomMessage(msg) {
        var slider = document.getElementById('zoomSlider') || document.getElementById('localChartZoomSlider');
        if (!slider) {
            return;
        }
        if (msg.reset) {
            var resetBtn = document.getElementById('zoomReset') || document.getElementById('localChartZoomReset');
            if (resetBtn) {
                resetBtn.click();
                return;
            }
            slider.value = 100;
        } else {
            var min = parseInt(slider.min || '50', 10);
            var max = parseInt(slider.max || '200', 10);
            var cur = parseInt(slider.value || '100', 10);
            var delta = parseInt(msg.delta || '0', 10);
            var next = Math.max(min, Math.min(max, cur + (delta * 5)));
            slider.value = next;
        }
        slider.dispatchEvent(new Event('input', { bubbles: true }));
    }

    function scheduleReconnect() {
        if (reconnectTimer) {
            return;
        }
        reconnectTimer = setTimeout(function () {
            reconnectTimer = null;
            connect();
        }, RECONNECT_MS);
    }

    function executePageAction(actionName, fallbackPath) {
        if (actionName === 'closeAllPopups') {
            if (Array.isArray(window._mxAllPopups)) {
                window._mxAllPopups.forEach(function (w) {
                    try { if (w && !w.closed) w.close(); } catch (e) { }
                });
                window._mxAllPopups = [];
            }
            var modal = document.getElementById('progressionsModal');
            if (modal && modal.classList.contains('show')) {
                var closeBtn = modal.querySelector('.btn-close');
                if (closeBtn) closeBtn.click();
            }
            if (window.opener && !window.opener.closed) {
                try { window.close(); } catch (e) { }
            }
            try { window.focus(); } catch (e) { }
            return true;
        }
        var selectorMap = {
            openChart: 'button[onclick^="openChartPopup"]',
            openProgressions: 'button[data-bs-target="#progressionsModal"]',
            openProgressionChart: 'button[onclick^="openProgressionChartPopups"]',
            openLatestTransitChart: 'button[onclick^="openLatestTransitChartPopup"]',
            openTransits: 'button[onclick^="openTransitsPopup"]'
        };
        var sel = selectorMap[actionName];
        if (sel) {
            var btn = document.querySelector(sel);
            if (btn) {
                btn.click();
                return true;
            }
        }
        if (actionName === 'openTransits') {
            var trPop = window.open('/HOROSCOPE/Transits', 'mca_transits_main',
                'popup=yes,width=780,height=560,resizable=yes,scrollbars=yes');
            if (trPop) {
                window._mxAllPopups = window._mxAllPopups || [];
                window._mxAllPopups.push(trPop);
                trPop.focus();
            }
            return true;
        }
        if (fallbackPath) {
            try { sessionStorage.setItem('mx_astro_pending_action', actionName); } catch (e) { }
            window.location.assign(fallbackPath);
        }
        return false;
    }

    function runPendingActionIfAny() {
        try {
            var pending = sessionStorage.getItem('mx_astro_pending_action');
            if (pending) {
                sessionStorage.removeItem('mx_astro_pending_action');
                setTimeout(function () { executePageAction(pending, null); }, 150);
            }
        } catch (e) { }
    }

    function connect() {
        try {
            socket = new WebSocket(BRIDGE_URL);
        } catch (e) {
            scheduleReconnect();
            return;
        }

        socket.onopen = function () {
            sendSection();
        };

        socket.onmessage = function (evt) {
            try {
                var msg = JSON.parse(evt.data);
                if (msg && msg.type === 'zoom') {
                    applyZoomMessage(msg);
                    return;
                }
                if (isPopupWindow) {
                    return;
                }
                if (msg && msg.type === 'navigate' && typeof msg.path === 'string' && msg.path.length > 0) {
                    window.location.assign(msg.path);
                } else if (msg && msg.type === 'action' && typeof msg.action === 'string') {
                    executePageAction(msg.action, msg.fallbackPath || null);
                }
            } catch (e) {
                // Ignore malformed payloads.
            }
        };

        socket.onclose = function () {
            socket = null;
            scheduleReconnect();
        };

        socket.onerror = function () {
            if (socket) {
                try { socket.close(); } catch (e) { }
            }
        };
    }

    function init() {
        runPendingActionIfAny();
        connect();
    }

    if (document.readyState === 'loading') {
        document.addEventListener('DOMContentLoaded', init);
    } else {
        init();
    }
})();

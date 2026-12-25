/*
 * Project : MCA-ASTRO / MX-Astro
 * File    : mx_astro_bridge.js
 * Version : 01.01.026
 * Purpose : Connects active MCA-ASTRO browser tab to local Logitech MX Creative Keypad plugin via WebSocket.
 */
(function () {
    'use strict';

    if (window.location.search.indexOf('popup=1') !== -1) {
        return;
    }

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
        var section = getCurrentSection();
        if (section) {
            socket.send(JSON.stringify({ type: 'section', section: section }));
        }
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
        var selectorMap = {
            openChart: 'button[onclick^="openChartPopup"]',
            openProgressions: 'button[data-bs-target="#progressionsModal"]',
            openProgressionChart: 'button[onclick^="openProgressionChartPopups"]'
        };
        var sel = selectorMap[actionName];
        if (sel) {
            var btn = document.querySelector(sel);
            if (btn) {
                btn.click();
                return true;
            }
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

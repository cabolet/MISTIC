(function () {
    window._openLcmHelp = async function (frmId, ownerWin) {
        const hostWin = (ownerWin && ownerWin.window) ? ownerWin : window;
        try {
            const resp = await fetch('/api/lcm/help?prj=1&frm=' + encodeURIComponent(frmId));
            if (!resp.ok) throw new Error('HTTP ' + resp.status);
            const data = await resp.json();
            const title = data.title || ('Help #' + frmId);
            const html = data.html || '';

            const w = 560, h = 620;
            const left = Math.min(Math.max(0, screen.availWidth - w - 20), Math.max(0, (hostWin.screenX || 0) + (hostWin.outerWidth || 640) + 12));
            const top = Math.max(20, hostWin.screenY || 40);

            const pop = window.open('', 'mca_lcm_help_' + frmId,
                'popup=yes,width=' + w + ',height=' + h + ',left=' + left + ',top=' + top +
                ',menubar=no,toolbar=no,location=no,status=no,resizable=yes,scrollbars=yes');
            if (!pop) {
                alert('Popup blocked by browser. Please allow popups for this site.');
                return;
            }

            const doc = pop.document;
            doc.open();
            doc.write(
                '<!DOCTYPE html><html><head><meta charset="utf-8"><title>' + title + '</title>' +
                '<style>' +
                'body{margin:0;padding:0;font-family:"Segoe UI",Arial,sans-serif;background:#fff;color:#222;font-size:13px;line-height:1.55;}' +
                '.hlp-hdr{position:sticky;top:0;display:flex;justify-content:space-between;align-items:center;padding:10px 14px;background:#0d6efd;color:#fff;font-weight:600;font-size:14px;}' +
                '.hlp-body{padding:14px 18px;}' +
                '.hlp-body h6{margin:0 0 8px 0;font-size:14px;color:#0d47a1;border-bottom:1px solid #e5e7eb;padding-bottom:4px;}' +
                '.hlp-body ul{padding-left:18px;margin:8px 0;}' +
                '.hlp-body li{margin-bottom:6px;}' +
                '.hlp-body code{background:#f3f4f6;padding:1px 4px;border-radius:3px;font-size:12px;}' +
                '</style>\x3C/head>\x3Cbody>' +
                '<div class="hlp-hdr"><span>&#x2753; ' + title + '</span></div>' +
                '<div class="hlp-body">' + html + '</div>' +
                '\x3C/body>\x3C/html>'
            );
            doc.close();
            pop.focus();
        } catch (err) {
            alert('Help load failed: ' + err.message);
        }
    };
})();

// Duack web host script — drives the KNI game loop via requestAnimationFrame.
let dotnetHelper = null;
let pendingStart = false;

function resizeCanvas() {
    const c = document.getElementById('theCanvas');
    if (!c) return;
    c.width = window.innerWidth;
    c.height = window.innerHeight;
}

function startGame() {
    console.log('[Duack] startGame called, dotnetHelper:', !!dotnetHelper);
    if (dotnetHelper) {
        dotnetHelper.invokeMethodAsync('StartGame').catch(e => {
            console.error('[Duack] StartGame failed:', e);
        });
        pendingStart = false;
    } else {
        pendingStart = true;
        console.log('[Duack] dotnetHelper not ready, deferring start');
    }
}

function initRenderJS(dotnetHelperRef) {
    console.log('[Duack] initRenderJS called');
    dotnetHelper = dotnetHelperRef;
    resizeCanvas();
    if (pendingStart) {
        console.log('[Duack] deferred startGame');
        dotnetHelper.invokeMethodAsync('StartGame').catch(e => {
            console.error('[Duack] deferred StartGame failed:', e);
        });
        pendingStart = false;
    }
    // tickJS is already running from DOMContentLoaded; don't start it again.
}

function tickJS() {
    try {
        if (dotnetHelper) {
            dotnetHelper.invokeMethod('TickDotNet');
        }
    } catch (e) {
        // A swallowed tick exception freezes the card and the fades with no trace
        // (the 2026-12-28 probe run hit exactly that), so every failure names itself.
        // The not-ready window before the first successful tick logs repeatedly but briefly.
        console.error('[Duack] tick failed:', e);
    }
    requestAnimationFrame(tickJS);
}

window.addEventListener('resize', resizeCanvas);
window.addEventListener('DOMContentLoaded', () => {
    resizeCanvas();
    requestAnimationFrame(tickJS);

    const btn = document.getElementById('start-btn');
    if (btn) {
        btn.addEventListener('click', (e) => {
            e.preventDefault();
            startGame();
        });
    }
    const boot = document.getElementById('boot-screen');
    if (boot) {
        boot.addEventListener('click', (e) => {
            if (e.target === boot || e.target.closest('.start-btn')) {
                e.preventDefault();
                startGame();
            }
        });
    }

    // Gamepad can start the game too (#160): any pressed button on any connected
    // pad starts it, so the whole input path is playable without touching the
    // mouse/keyboard. The same press attempts the audio resume: Firefox counts a
    // gamepad press as a user-activation gesture, so a pad-started run is audible
    // without a click there; Chromium is not, and the amber hint stays until the
    // first real click/keypress (the shared duack-webaudio.js hint covers that).
    setInterval(function () {
        try {
            var bootEl = document.getElementById('boot-screen');
            if (!bootEl || bootEl.style.display === 'none') return;
            var pads = navigator.getGamepads ? navigator.getGamepads() : [];
            for (var i = 0; i < pads.length; i++) {
                var pad = pads[i];
                if (!pad || !pad.connected) continue;
                for (var b = 0; b < pad.buttons.length; b++) {
                    if (pad.buttons[b] && pad.buttons[b].pressed) {
                        console.log('[Duack] gamepad start: pad=' + i + ' button=' + b);
                        startGame();
                        if (window.DuackAudio && DuackAudio.sfx && DuackAudio.sfx.resumeAudioContext) {
                            DuackAudio.sfx.resumeAudioContext();
                        }
                        return;
                    }
                }
            }
        } catch (e) { /* pad not readable yet */ }
    }, 100);
});

// The transition meter's bar widths are applied straight from the game tick through
// the synchronous interop (IJSInProcessRuntime): Blazor's render batches landed late
// on Edge and the bars stepped. Widths only - the meter's labels still ride Blazor.
window.duackSetMeter = function (outPct, inPct) {
    var out = document.querySelector('.meter-out');
    var inn = document.querySelector('.meter-in');
    if (out) out.style.width = outPct + '%';
    if (inn) inn.style.width = inPct + '%';
};

// The volume slider is an uncontrolled input: Chromium keeps its DOM value after
// interaction and ignores Blazor's attribute write-back, so a gamepad stick adjust
// moved the level but not the thumb. The pad path sets the DOM value directly.
window.duackSetVolume = function (v) {
    var s = document.getElementById('volume-slider');
    if (s) s.value = v;
};

// The settings-restored tooltip (exp 12, #237): the same fixed pill the shared audio
// hint uses, green instead of amber, and - unlike the audio hint, which shows from page
// load because the policy it warns about is decided from load - this one is shown only
// after the boot screen, once, by the page's tick: the game reports a restored payload,
// the pill says so, auto-hides after 6 s, and a click dismisses it early.
window.duackShowSettingsTip = function (text, seconds) {
    var tip = document.getElementById('settings-restored-tip');
    if (tip) {
        tip.textContent = text;
        tip.style.display = 'block';
        clearTimeout(tip._hide);
        tip._hide = setTimeout(function () { tip.style.display = 'none'; }, seconds || 6000);
        return;
    }
    tip = document.createElement('div');
    tip.id = 'settings-restored-tip';
    tip.textContent = text;
    tip.style.position = 'fixed';
    tip.style.top = '0.5rem';
    tip.style.left = '50%';
    tip.style.transform = 'translateX(-50%)';
    tip.style.padding = '0.4rem 0.9rem';
    tip.style.background = '#1e293b';
    tip.style.color = '#4ade80';
    tip.style.borderRadius = '6px';
    tip.style.fontFamily = 'system-ui, sans-serif';
    tip.style.fontSize = '0.85rem';
    tip.style.zIndex = '1100';
    tip.style.cursor = 'pointer';
    tip.onclick = function () { tip.style.display = 'none'; };
    document.body.appendChild(tip);
    tip._hide = setTimeout(function () { tip.style.display = 'none'; }, seconds || 6000);
};

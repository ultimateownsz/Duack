// duack-music.js — Duack's framework-free music bridge (Duack.MonoGame.Web adapter; exp 17, #297).
//
// One HTML <audio> element behind window.DuackAudio.music: play/pause/stop/position/
// duration/seek plus the wantPlaying retry-on-gesture, so a track started before the
// browser allows audio goes audible mid-position at the first click/keypress (MonoGame's
// documented activation contract). Ported from MonsterProjectWeb's production
// mpw-music.js (the dogfood probe vehicle, #297) under the JS asset contract's namespace:
// window.DuackAudio.music, one sub-object per capability, never a new top-level global.
//
// Key behaviors carried from the production original:
// - the element is created lazily on first play (new Audio(), not in the DOM) — no init
//   step, so the C# host has no install-before-gesture ceremony;
// - isStopped() is wantPlaying-aware: a pre-gesture start (element paused, wantPlaying
//   armed) is NOT a stopped track, so the music backend's natural-end detection cannot
//   read an autoplay-blocked track as "ended" and silently advance the playlist;
// - isPlaying() requires readyState >= 2 (actually producing sound), and seek refuses
//   while the duration is unknown (the backend's seek-verify loop retries).
//
// The gesture retry uses always-on document listeners: a retry only acts while wantPlaying
// holds and the element is still paused, so the cost outside the blocked window is a
// boolean check per click/keypress.

(function () {
    'use strict';

    let element = null;
    let wantPlaying = false;

    function ensureElement() {
        if (element) return element;
        element = new Audio();
        element.preload = 'auto';
        element.addEventListener('ended', function () { wantPlaying = false; });
        return element;
    }

    function isAudible() {
        return !!element && !element.paused && !element.ended && element.readyState >= 2;
    }

    function startPlayback(url) {
        const el = ensureElement();
        wantPlaying = true;
        // One element for the bridge's lifetime: volume carries across src swaps, and the
        // browser fetches/streams/timestamps the media itself.
        if (el.src !== new URL(url, document.baseURI).href) {
            el.src = url;
            el.load();
        }
        const attempt = el.play();
        if (attempt) {
            attempt.catch(function (error) {
                // Autoplay-blocked (NotAllowedError before the first user gesture): the
                // gesture retry below makes it audible mid-position at the first allowed
                // gesture. A gamepad press is not a user-activation gesture in Chromium.
                console.warn('[Duack] music start refused (' + error.name + '); retrying on the next user gesture');
            });
        }
    }

    function retryIfBlocked() {
        if (!element || !wantPlaying || !element.paused) return;
        if (element.readyState < 2) return;
        const attempt = element.play();
        if (attempt) attempt.catch(function () { /* next gesture */ });
    }

    document.addEventListener('pointerdown', retryIfBlocked);
    document.addEventListener('keydown', retryIfBlocked);

    window.DuackAudio = window.DuackAudio || {};
    window.DuackAudio.music = {
        play: startPlayback,

        stop: function () {
            wantPlaying = false;
            if (!element) return;
            try { element.pause(); } catch (e) { /* already stopped */ }
            try { element.currentTime = 0; } catch (e) { /* not seekable yet */ }
        },

        pause: function () {
            wantPlaying = false;
            if (element) element.pause();
        },

        resume: function () {
            wantPlaying = true;
            if (!element) return;
            const attempt = element.play();
            if (attempt) attempt.catch(function () { /* gesture retry covers it */ });
        },

        setVolume: function (v) {
            if (element) element.volume = Math.max(0, Math.min(1, v));
        },

        setLooping: function (loop) {
            if (element) element.loop = !!loop;
        },

        position: function () { return element ? element.currentTime : 0; },

        duration: function () {
            return (element && isFinite(element.duration)) ? element.duration : 0;
        },

        isPlaying: isAudible,

        // wantPlaying-aware: a pre-gesture start is a track that wants to play, not a
        // stopped one (the backend's natural-end detection reads this).
        isStopped: function () {
            return !element || element.ended || (!wantPlaying && element.paused);
        },

        seek: function (seconds) {
            if (!element || !isFinite(element.duration)) return false;
            try {
                element.currentTime = Math.max(0, Math.min(seconds, element.duration));
                return true;
            } catch (e) {
                return false;
            }
        },

        // Page-visible diagnostics: the answer to a silent failure without a debugger
        // (the dogfood report's bisect probe, in one object).
        state: function () {
            return {
                element: element != null,
                src: element != null ? element.currentSrc : '',
                readyState: element != null ? element.readyState : -1,
                paused: element != null ? element.paused : true,
                ended: element != null ? element.ended : false,
                muted: element != null ? element.muted : false,
                volume: element != null ? element.volume : 0,
                position: this.position(),
                duration: this.duration(),
                wantPlaying: wantPlaying
            };
        }
    };
})();

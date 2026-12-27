// duack-music.js — Duack's framework-free music bridge (exp 17, #297).
//
// One HTML <audio> element behind window.DuackAudio.music: play/pause/stop/position/
// duration/seek plus a wantPlaying retry-on-gesture, so a track started before the
// browser allows audio goes audible mid-position at the first click/keypress (MonoGame's
// documented activation contract). This is the music sibling of the sfx bridge; a new
// adapter adds a sub-object to the DuackAudio namespace, never a new top-level global.
(function () {
    'use strict';

    var element = null;
    var wantPlaying = false;
    var gestureWired = false;

    var GESTURES = ['pointerdown', 'touchend', 'keydown'];

    function isAudible() {
        return element != null && !element.paused && !element.ended;
    }

    function armGestureRetry() {
        if (gestureWired) return;
        gestureWired = true;
        for (var i = 0; i < GESTURES.length; i++) {
            window.addEventListener(GESTURES[i], onGesture, { passive: true });
        }
    }

    function disarmGestureRetry() {
        if (!gestureWired) return;
        gestureWired = false;
        for (var i = 0; i < GESTURES.length; i++) {
            window.removeEventListener(GESTURES[i], onGesture);
        }
    }

    function onGesture() {
        if (!wantPlaying || isAudible()) {
            disarmGestureRetry();
            return;
        }
        // Retry mid-position: the element kept its src and currentTime while the start
        // was refused, so the first allowed gesture resumes exactly where it should be.
        var attempt = element.play();
        if (attempt) {
            attempt.then(disarmGestureRetry).catch(function () { /* stay armed */ });
        } else {
            disarmGestureRetry();
        }
    }

    function startPlayback(url) {
        if (element == null) {
            console.warn('[Duack] duack-music play before init; ignoring', url);
            return;
        }
        var absolute = new URL(url, document.baseURI).href;
        if (element.src !== absolute) {
            element.src = absolute;
            element.load();
        }
        wantPlaying = true;
        var attempt = element.play();
        if (attempt) {
            attempt.catch(function (error) {
                // NotAllowedError before the first user gesture: stay armed, retry on gesture.
                console.warn('[Duack] music start refused (' + error.name + '); retrying on the next user gesture');
                armGestureRetry();
            });
        }
    }

    window.DuackAudio = window.DuackAudio || {};
    window.DuackAudio.music = {
        init: function () {
            if (element != null) return;
            element = document.createElement('audio');
            element.id = 'duack-music';
            element.preload = 'auto';
            element.addEventListener('ended', function () { wantPlaying = false; });
            document.body.appendChild(element);
        },

        play: startPlayback,

        pause: function () {
            wantPlaying = false;
            disarmGestureRetry();
            if (element != null) element.pause();
        },

        resume: function () {
            wantPlaying = true;
            if (element != null) {
                var attempt = element.play();
                if (attempt) attempt.catch(function () { armGestureRetry(); });
            }
        },

        stop: function () {
            wantPlaying = false;
            disarmGestureRetry();
            if (element == null) return;
            element.pause();
            try { element.currentTime = 0; } catch (e) { /* not seekable yet */ }
        },

        position: function () {
            return element != null && isFinite(element.currentTime) ? element.currentTime : 0;
        },

        duration: function () {
            return element != null && isFinite(element.duration) ? element.duration : 0;
        },

        seek: function (seconds) {
            if (element == null) return false;
            try { element.currentTime = seconds; return true; } catch (e) { return false; }
        },

        setVolume: function (volume) {
            if (element != null) {
                element.volume = Math.min(1, Math.max(0, volume));
            }
        },

        setLooping: function (loop) {
            if (element != null) element.loop = !!loop;
        },

        isPlaying: isAudible,

        isStopped: function () {
            return element == null || element.paused || element.ended;
        },

        // Page-visible diagnostics: the answer to a silent failure without a debugger
        // (the dogfood report's bisect probe, in one object). console.log(DuackAudio.music.state()).
        state: function () {
            return {
                element: element != null,
                src: element != null ? element.currentSrc : '',
                readyState: element != null ? element.readyState : -1,
                paused: element != null ? element.paused : true,
                ended: element != null ? element.ended : true,
                muted: element != null ? element.muted : true,
                volume: element != null ? element.volume : 0,
                position: this.position(),
                duration: this.duration(),
                wantPlaying: wantPlaying
            };
        }
    };
})();

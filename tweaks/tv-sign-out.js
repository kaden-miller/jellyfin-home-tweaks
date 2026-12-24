/*
 * LG TV: make "Sign Out" go to the profile picker instead of the server-entry screen.
 *
 * The LG app tells the web interface it supports multiple servers. The interface
 * then sends you to the "enter server address" screen on sign-out. Answering "no"
 * to that one question makes sign-out land on the login screen for this server.
 *
 * Side effect: the "Select Server" item disappears from the TV's menu.
 *
 * Written in old-style JavaScript on purpose: older LG TVs run old browsers.
 */
(function () {
    'use strict';

    // Only touch the LG TV app; phones and browsers are left alone.
    if (!/web0s/i.test(navigator.userAgent)) return;

    function patch() {
        var host = window.NativeShell && window.NativeShell.AppHost;
        if (!host || host.__singleServer) return;

        var original = host.supports;
        host.supports = function (command) {
            if (String(command).toLowerCase() === 'multiserver') return false;
            return original.apply(this, arguments);
        };
        host.__singleServer = true;
    }

    // The TV app adds its side after the page loads, so keep checking.
    patch();
    setInterval(patch, 500);
})();

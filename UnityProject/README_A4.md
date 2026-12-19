# Drift Pulse A4 — Android test project

This is an **uncompiled Unity project candidate**, not an APK. Existing V28 WebGL game runs in a native WebView, not in Unity's mesh renderer. Game HTML is identical to A3. Actual ad IDs remain in the configuration source, but A4 uses only Google's demo app/unit IDs. No real ads, revenue, or store-ready claim. No account tokens included.

## Repository / Build Automation
- Extract `UnityProject/` at the repository root. Leave the website `index.html` untouched.
- Branch: `main`; Project subfolder path: `UnityProject`; scene: `Assets/Scenes/DriftPulse.unity` (enabled in EditorBuildSettings).
- Windows Micro free-tier eligible; Android SDK 35; APK, auto-generated debug keystore. Keep automatic and scheduled builds off.
- Editor version: 6000.0.58f2 or a supported newer 6000.0 patch if unavailable. No build profile path required.
- UPM imports Google Mobile Ads 10.7.0 and Gree WebView (Git master package-nofragment). First build must verify package resolution, SDK's Android dependency manager, native manifest and player compilation. WebView package is not pinned to a commit; resolve/pin after first successful import. SDK version is a test baseline, not a release recommendation.
- Test build: verify V28, WebView rendering, local save, audio, privacy flow, opt-in rewarded ads and exact reward rules on Android. A3 uses 5 / 10 ads, and double coins. No reward on incomplete ad. No live testing.
- A4 does not include Apple signing, store acceptance, Unity renderer port or release privacy configuration.

## Verification done here
ZIP integrity, JSON, scene GUID reference and original HTML SHA256 comparison. Unity Editor and SDK not installed in the execution environment. C# compile, Android build and on-device test remain pending.

Sources: https://docs.unity.com/en-us/build-automation/basic-build-configuration/overview ; https://developers.google.com/admob/unity/quick-start ; https://github.com/gree/unity-webview ; https://github.com/googleads/googleads-mobile-unity/releases

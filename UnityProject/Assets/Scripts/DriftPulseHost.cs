using UnityEngine;
using System;
using System.Collections;
using System.Collections.Concurrent;
using System.IO;
using System.Text.RegularExpressions;
using UnityEngine.Networking;
using Gree.UnityWebView;
using GoogleMobileAds.Api;
using GoogleMobileAds.Ump.Api;

namespace DriftPulse {
public sealed class DriftPulseHost : MonoBehaviour {
    // Demo units are enforced unless DP_LIVE_ADS is explicitly enabled for a release.
    WebViewObject web;
    RewardedAd cached;
    bool initialized, initializing, loading, busy, consentBusy, loadedPage;
    string activeId;
    float loadedAt, nextRetry;
    readonly ConcurrentQueue<Action> main = new ConcurrentQueue<Action>();
    void Post(Action a) => main.Enqueue(a);
    string Unit {
        get {
#if UNITY_IOS
            return DriftPulseAdConfig.TestMode ? DriftPulseAdConfig.IosTestReward : DriftPulseAdConfig.IosReward;
#else
            return DriftPulseAdConfig.TestMode ? DriftPulseAdConfig.AndroidTestReward : DriftPulseAdConfig.AndroidReward;
#endif
        }
    }
    IEnumerator Start() {
#if !UNITY_ANDROID && !UNITY_IOS
        Debug.LogWarning("Drift Pulse: Android/iOS device build required."); yield break;
#else
        Screen.orientation = ScreenOrientation.Portrait;
        Application.targetFrameRate = 60;
        string src = Path.Combine(Application.streamingAssetsPath, "index.html");
        string dst = Path.Combine(Application.persistentDataPath, "index.html");
        if (src.Contains("://")) {
            using (var req = UnityWebRequest.Get(src)) {
                yield return req.SendWebRequest();
                if (req.result != UnityWebRequest.Result.Success) { Debug.LogError(req.error); yield break; }
                File.WriteAllBytes(dst, req.downloadHandler.data);
            }
        } else File.Copy(src, dst, true);
        web = new GameObject("DriftPulseWebView").AddComponent<WebViewObject>();
        web.Init(cb: msg => Post(() => OnMessage(msg)), err: msg => Debug.LogError(msg),
          ld: url => { loadedPage = true; UpdatePrivacyButton(); }, enableWKWebView: true, zoom: false);
        float deadline = Time.realtimeSinceStartup + 15;
        while (!web.IsInitialized() && Time.realtimeSinceStartup < deadline) yield return null;
        if (!web.IsInitialized()) { Debug.LogError("WebView initialization failed."); yield break; }
        web.SetMargins(0,0,0,0);
        web.SetTextZoom(100);
        web.SetVisibility(true);
        web.LoadURL(new Uri(dst).AbsoluteUri);
        BeginConsent();
#endif
    }
    void Update() {
        while (main.TryDequeue(out var a)) { try { a(); } catch(Exception e) { Debug.LogException(e); } }
        if (initialized && !busy && !loading && Time.realtimeSinceStartup >= nextRetry) {
            if (cached != null && Time.realtimeSinceStartup - loadedAt > 3500) { cached.Destroy(); cached = null; }
            if (cached == null) LoadAd();
        }
    }
    void BeginConsent() {
        consentBusy = true;
        ConsentInformation.Update(new ConsentRequestParameters(), error => Post(() => {
            if (error != null) { consentBusy = false; UpdatePrivacyButton(); InitIfAllowed(); return; }
            web.SetVisibility(false);
            ConsentForm.LoadAndShowConsentFormIfRequired(formError => Post(() => {
                web.SetVisibility(true); consentBusy = false; UpdatePrivacyButton(); InitIfAllowed();
            }));
        }));
    }
    void UpdatePrivacyButton() {
        if (web != null && loadedPage) web.EvaluateJS("window.dpPrivacyRequired&&window.dpPrivacyRequired(" +
            (ConsentInformation.PrivacyOptionsRequirementStatus == PrivacyOptionsRequirementStatus.Required ? "true" : "false") + ")");
    }
    void InitIfAllowed() {
        if (!ConsentInformation.CanRequestAds() || initialized || initializing) return;
        initializing = true;
        MobileAds.Initialize(status => Post(() => { initializing = false; initialized = true; LoadAd(); }));
    }
    void LoadAd() {
        if (!initialized || loading || busy || consentBusy || !ConsentInformation.CanRequestAds() || string.IsNullOrWhiteSpace(Unit)) return;
        loading = true;
        RewardedAd.Load(Unit, new AdRequest(), (ad, error) => Post(() => {
            loading = false;
            if (error != null || ad == null) { nextRetry = Time.realtimeSinceStartup + 30; return; }
            if (!ConsentInformation.CanRequestAds()) { ad.Destroy(); return; }
            cached?.Destroy(); cached = ad; loadedAt = Time.realtimeSinceStartup;
        }));
    }
    void OnMessage(string msg) {
        if (msg == "privacy") {
            if (busy || consentBusy) return;
            consentBusy = true; cached?.Destroy(); cached = null; web.SetVisibility(false);
            ConsentForm.ShowPrivacyOptionsForm(error => Post(() => {
                web.SetVisibility(true); consentBusy = false; UpdatePrivacyButton(); InitIfAllowed(); LoadAd();
            })); return;
        }
        var p = msg.Split('|');
        if (p.Length != 3 || p[0] != "reward" || !Regex.IsMatch(p[1], @"^dp\d{10,16}_\d{1,9}$") ||
           (p[2] != "compact" && p[2] != "police" && p[2] != "double")) return;
        if (busy || consentBusy || !ConsentInformation.CanRequestAds() || cached == null || !cached.CanShowAd()) {
            Reply(p[1], "unavailable"); LoadAd(); return;
        }
        busy = true; activeId = p[1]; var id = activeId; var ad = cached; cached = null;
        bool earned = false, closed = false;
        web.SetVisibility(false);
        void Finish(string result) {
            if (closed) return; closed = true;
            if (!earned) Reply(id,result);
            activeId = null; busy = false; web.SetVisibility(true); ad.Destroy(); LoadAd();
        }
        ad.OnAdFullScreenContentClosed += () => Post(() => Finish("closed"));
        ad.OnAdFullScreenContentFailed += error => Post(() => Finish("unavailable"));
        try { ad.Show(reward => Post(() => {
            if (closed || earned || activeId != id) return;
            earned = true; Reply(id,"earned");
        })); } catch(Exception e) { Debug.LogException(e); Finish("unavailable"); }
    }
    void Reply(string id, string result) {
        if (web != null) web.EvaluateJS("window.dpRewardResult&&window.dpRewardResult('" + id + "','" + result + "')");
    }
    void OnDestroy() { cached?.Destroy(); if (web != null) Destroy(web.gameObject); }
}
}

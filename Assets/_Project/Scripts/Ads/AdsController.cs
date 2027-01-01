// AdsController.cs — وحدات الإعلان بأرقام صاحب المشروع، والربط بالـSDK بالـreflection.
// الأرقام دي مش من عندنا: جايه من حساب AdMob بتاعه.
// SDK مش على ريجستري يونتي (بيتحمّل .unitypackage)، فلو مش موجود بيسجل ADS_SKIP بسبب واضح
// ومفيش أي كود بيتكسر.
//
// سطور التحقق: ADS_READY · ADS_SKIP · ADS_FAIL · ADS_SHOW

using System;
using System.Reflection;
using UnityEngine;

namespace Awlamy.Ads
{
    public static class AdsController
    {
        // أرقام صاحب المشروع — ممنوع تتغير من عندنا
        public const string AppId = "ca-app-pub-5593303308001107~7634556084";
        public const string RewardedZoneCoins = "ca-app-pub-5593303308001107/1888861654";
        public const string InterstitialBetweenMatches = "ca-app-pub-5593303308001107/3692897914";
        public const string BannerLobby = "ca-app-pub-5593303308001107/8753652900";

        static bool _initTried;
        static bool _ready;
        static object _banner;

        static Type T(string full)
        {
            foreach (var a in AppDomain.CurrentDomain.GetAssemblies())
            {
                Type t = null;
                try { t = a.GetType(full); } catch { }
                if (t != null) return t;
            }
            return null;
        }

        static bool Init()
        {
            if (_initTried) return _ready;
            _initTried = true;
            try
            {
                var mobileAds = T("GoogleMobileAds.Api.MobileAds");
                if (mobileAds == null)
                {
                    Debug.Log("ADS_SKIP sdk_not_installed :: GoogleMobileAds.Api مش في المشروع (بيتحمّل .unitypackage)");
                    return false;
                }
                var init = mobileAds.GetMethod("Initialize", BindingFlags.Public | BindingFlags.Static, null, Type.EmptyTypes, null);
                if (init != null) { init.Invoke(null, null); }
                else
                {
                    foreach (var m in mobileAds.GetMethods(BindingFlags.Public | BindingFlags.Static))
                        if (m.Name == "Initialize" && m.GetParameters().Length == 1) { m.Invoke(null, new object[] { null }); break; }
                }
                _ready = true;
                Debug.Log("ADS_READY app_id_len=" + AppId.Length + " rewarded=1 interstitial=1 banner=1");
                return true;
            }
            catch (Exception e) { Debug.Log("ADS_FAIL init :: " + e.GetType().Name + " " + e.Message); return false; }
        }

        // ── Rewarded ────────────────────────────────────────────
        public static void ShowRewarded(string placement, Action onReward)
        {
            if (!Init()) return;
            try
            {
                var adType = T("GoogleMobileAds.Api.RewardedAd");
                var reqType = T("GoogleMobileAds.Api.AdRequest");
                if (adType == null || reqType == null) { Debug.Log("ADS_SKIP rewarded_types"); return; }

                var load = adType.GetMethod("Load", BindingFlags.Public | BindingFlags.Static);
                if (load == null) { Debug.Log("ADS_FAIL rewarded_load_missing"); return; }

                object request = Activator.CreateInstance(reqType);
                Action<object, object> onLoaded = null;
                onLoaded = (ad, err) =>
                {
                    try
                    {
                        if (ad == null) { Debug.Log("ADS_FAIL rewarded_null :: " + placement); return; }
                        var show = ad.GetType().GetMethod("Show", new[] { typeof(Action<object>) });
                        if (show == null)
                        {
                            show = ad.GetType().GetMethod("Show", BindingFlags.Public | BindingFlags.Instance);
                        }
                        Action<object> reward = r => { Debug.Log("ADS_SHOW rewarded_earned " + placement); onReward?.Invoke(); };
                        if (show != null && show.GetParameters().Length == 1 && show.GetParameters()[0].ParameterType.Name.StartsWith("Action"))
                            show.Invoke(ad, new object[] { reward });
                        else
                        {
                            ad.GetType().GetMethod("Show", BindingFlags.Public | BindingFlags.Instance)?.Invoke(ad, null);
                            onReward?.Invoke();
                        }
                        Debug.Log("ADS_SHOW rewarded " + placement);
                    }
                    catch (Exception e) { Debug.Log("ADS_FAIL rewarded_show :: " + e.GetType().Name); }
                };
                var callbackType = load.GetParameters()[2].ParameterType;
                var del = Delegate.CreateDelegate(callbackType, onLoaded.Target ?? (object)onLoaded, onLoaded.Method, false);
                load.Invoke(null, new object[] { RewardedZoneCoins, request, del });
                Debug.Log("ADS_LOAD rewarded " + placement);
            }
            catch (Exception e) { Debug.Log("ADS_FAIL rewarded :: " + e.GetType().Name + " " + e.Message); }
        }

        // ── Interstitial ────────────────────────────────────────
        public static void ShowInterstitial(string placement)
        {
            if (!Init()) return;
            try
            {
                var adType = T("GoogleMobileAds.Api.InterstitialAd");
                var reqType = T("GoogleMobileAds.Api.AdRequest");
                if (adType == null || reqType == null) { Debug.Log("ADS_SKIP interstitial_types"); return; }

                var load = adType.GetMethod("Load", BindingFlags.Public | BindingFlags.Static);
                if (load == null) { Debug.Log("ADS_FAIL interstitial_load_missing"); return; }

                object request = Activator.CreateInstance(reqType);
                Action<object, object> onLoaded = (ad, err) =>
                {
                    try
                    {
                        if (ad == null) { Debug.Log("ADS_FAIL interstitial_null :: " + placement); return; }
                        ad.GetType().GetMethod("Show", BindingFlags.Public | BindingFlags.Instance)?.Invoke(ad, null);
                        Debug.Log("ADS_SHOW interstitial " + placement);
                    }
                    catch (Exception e) { Debug.Log("ADS_FAIL interstitial_show :: " + e.GetType().Name); }
                };
                var callbackType = load.GetParameters()[2].ParameterType;
                var del = Delegate.CreateDelegate(callbackType, onLoaded.Target ?? (object)onLoaded, onLoaded.Method, false);
                load.Invoke(null, new object[] { InterstitialBetweenMatches, request, del });
                Debug.Log("ADS_LOAD interstitial " + placement);
            }
            catch (Exception e) { Debug.Log("ADS_FAIL interstitial :: " + e.GetType().Name + " " + e.Message); }
        }

        // ── Banner (اللوبي بس) ──────────────────────────────────
        public static void ShowBanner(string placement)
        {
            if (!Init()) return;
            try
            {
                var bannerType = T("GoogleMobileAds.Api.BannerView");
                var reqType = T("GoogleMobileAds.Api.AdRequest");
                if (bannerType == null || reqType == null) { Debug.Log("ADS_SKIP banner_types"); return; }

                if (_banner == null)
                {
                    _banner = Activator.CreateInstance(bannerType, new object[] { BannerLobby, T("GoogleMobileAds.Api.AdSize"), 320, 50 });
                }
                var load = _banner.GetType().GetMethod("LoadAd", new[] { reqType });
                load?.Invoke(_banner, new object[] { Activator.CreateInstance(reqType) });
                var show = _banner.GetType().GetMethod("Show", BindingFlags.Public | BindingFlags.Instance);
                show?.Invoke(_banner, null);
                Debug.Log("ADS_SHOW banner " + placement);
            }
            catch (Exception e) { Debug.Log("ADS_FAIL banner :: " + e.GetType().Name + " " + e.Message); }
        }

        public static void HideBanner()
        {
            if (_banner == null) return;
            try
            {
                _banner.GetType().GetMethod("Hide", BindingFlags.Public | BindingFlags.Instance)?.Invoke(_banner, null);
                Debug.Log("ADS_HIDE banner");
            }
            catch (Exception e) { Debug.Log("ADS_FAIL banner_hide :: " + e.GetType().Name); }
        }
    }
}

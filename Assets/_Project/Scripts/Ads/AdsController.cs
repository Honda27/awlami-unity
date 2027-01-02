// AdsController.cs — وحدات الإعلان بأرقام صاحب المشروع.
// الـSDK نفسه مدمج في المشروع: Packages/com.google.ads.mobile-11.8.0.tgz (Google Mobile Ads v11.8.0).
// لما التعريف AWLAMI_ADMOB يكون مفعّل، الكود بينادي الـSDK مباشرة (أنواع، مش reflection).
// لو التعريف مش مفعّل، بيرجع لمسار reflection ويسجل ADS_SKIP — اللعبة بتكمل بدون إعلانات.
//
// نسخة ٢ بعد مراجعة ٢ يناير: بوابة الموافقة موصولة.
//   • Init() بتبدأ بـAdsConsent.CanShowAds — مفيش MobileAds.Initialize قبل موافقة (عيب حاجز ٣)
//   • كل ShowRewarded / ShowInterstitial / ShowBanner ليها نفس البوابة
//   • HideBanner مش محتاج بوابة (مفيش تحميل ولا عرض)
//
// سطور التحقق: ADS_READY · ADS_SKIP · ADS_FAIL · ADS_SHOW · ADS_HIDE · CONSENT_BLOCK

using System;
using UnityEngine;

#if AWLAMI_ADMOB
using GoogleMobileAds.Api;
#endif

namespace Awlamy.Ads
{
    public static class AdsController
    {
        // أرقام صاحب المشروع — ممنوع تتغير من عندنا
        public const string AppId = "ca-app-pub-5593303308001107~7634556084";
        public const string RewardedZoneCoins = "ca-app-pub-5593303308001107/1888861654";
        public const string InterstitialBetweenMatches = "ca-app-pub-5593303308001107/3692897914";
        public const string BannerLobby = "ca-app-pub-5593303308001107/8753652900";

        static bool _consentLoaded;

        /// <summary>بيتنادى مرة عند الإقلاع من البوتستراب. بيقرا قرار اللاعب المحفوظ.</summary>
        public static void Boot()
        {
            if (_consentLoaded) return;
            _consentLoaded = true;
            AdsConsent.Load();
        }

        /// <summary>الحرس الوحيد. كل مسار إعلان بيعدي من هنا.</summary>
        static bool Gate(string placement)
        {
            Boot();
            return AdsConsent.CanShowAds(placement);
        }

#if AWLAMI_ADMOB

        static bool _init;
        static BannerView _banner;
        static RewardedAd _rewarded;
        static InterstitialAd _interstitial;

        static bool Init()
        {
            // قبل أي حاجة: موافقة. لو مفيش، مفيش Initialize خالص.
            if (!Gate("init")) return false;
            if (_init) return true;
            _init = true;
            try
            {
                MobileAds.Initialize(status =>
                    Debug.Log("ADS_READY sdk=11.8.0 app_id_len=" + AppId.Length +
                              " rewarded=1 interstitial=1 banner=1"));
                return true;
            }
            catch (Exception e) { Debug.Log("ADS_FAIL init :: " + e.GetType().Name + " " + e.Message); return false; }
        }

        // ── Rewarded ────────────────────────────────────────────
        public static void ShowRewarded(string placement, Action onReward)
        {
            if (!Gate("rewarded:" + placement)) return;
            if (!Init()) return;
            try
            {
                if (_rewarded != null && _rewarded.CanShowAd())
                {
                    PresentRewarded(placement, onReward);
                    return;
                }
                RewardedAd.Load(RewardedZoneCoins, new AdRequest(), (RewardedAd ad, LoadAdError error) =>
                {
                    if (error != null || ad == null)
                    {
                        Debug.Log("ADS_FAIL rewarded_load " + placement + " :: " + (error != null ? error.GetMessage() : "null"));
                        return;
                    }
                    _rewarded = ad;
                    Debug.Log("ADS_LOAD rewarded " + placement);
                    PresentRewarded(placement, onReward);
                });
            }
            catch (Exception e) { Debug.Log("ADS_FAIL rewarded :: " + e.GetType().Name + " " + e.Message); }
        }

        static void PresentRewarded(string placement, Action onReward)
        {
            try
            {
                _rewarded.Show((Reward reward) =>
                {
                    Debug.Log("ADS_SHOW rewarded " + placement + " amount=" + reward.Amount + " type=" + reward.Type);
                    // المكافأة على السيرفر — الكولباك ده مجرد إشارة إن الإعلان خلص
                    Awlamy.Economy.ServerWallet.ClaimAdReward(placement);
                    onReward?.Invoke();
                });
                _rewarded = null;
            }
            catch (Exception e) { Debug.Log("ADS_FAIL rewarded_show :: " + e.GetType().Name); }
        }

        // ── Interstitial ────────────────────────────────────────
        public static void ShowInterstitial(string placement)
        {
            if (!Gate("interstitial:" + placement)) return;
            if (!Init()) return;
            try
            {
                if (_interstitial != null && _interstitial.CanShowAd())
                {
                    _interstitial.Show();
                    _interstitial = null;
                    Debug.Log("ADS_SHOW interstitial " + placement);
                    return;
                }
                InterstitialAd.Load(InterstitialBetweenMatches, new AdRequest(), (InterstitialAd ad, LoadAdError error) =>
                {
                    if (error != null || ad == null)
                    {
                        Debug.Log("ADS_FAIL interstitial_load " + placement + " :: " + (error != null ? error.GetMessage() : "null"));
                        return;
                    }
                    _interstitial = ad;
                    ad.Show();
                    _interstitial = null;
                    Debug.Log("ADS_SHOW interstitial " + placement);
                });
            }
            catch (Exception e) { Debug.Log("ADS_FAIL interstitial :: " + e.GetType().Name + " " + e.Message); }
        }

        // ── Banner (اللوبي بس) ──────────────────────────────────
        public static void ShowBanner(string placement)
        {
            if (!Gate("banner:" + placement)) return;
            if (!Init()) return;
            try
            {
                if (_banner == null)
                {
                    _banner = new BannerView(BannerLobby, AdSize.Banner, AdPosition.Bottom);
                    _banner.OnBannerAdLoaded += () => Debug.Log("ADS_SHOW banner_loaded " + placement);
                    _banner.OnBannerAdLoadFailed += err => Debug.Log("ADS_FAIL banner_load :: " + err.GetMessage());
                }
                _banner.LoadAd(new AdRequest());
                _banner.Show();
                Debug.Log("ADS_SHOW banner " + placement);
            }
            catch (Exception e) { Debug.Log("ADS_FAIL banner :: " + e.GetType().Name + " " + e.Message); }
        }

        public static void HideBanner()
        {
            if (_banner == null) return;
            try { _banner.Hide(); Debug.Log("ADS_HIDE banner"); }
            catch (Exception e) { Debug.Log("ADS_FAIL banner_hide :: " + e.GetType().Name); }
        }

#else
        // ── مسار بدون SDK: reflection، ومفيش أي كود بيتكسر ──
        static bool _tried, _ready;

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
            if (!Gate("init")) return false;
            if (_tried) return _ready;
            _tried = true;
            var mobileAds = T("GoogleMobileAds.Api.MobileAds");
            if (mobileAds == null)
            {
                Debug.Log("ADS_SKIP sdk_not_installed :: التعريف AWLAMI_ADMOB مش مفعّل والحزمة مش محمّلة");
                return false;
            }
            _ready = true;
            Debug.Log("ADS_READY reflection_path");
            return true;
        }

        public static void ShowRewarded(string placement, Action onReward)
        {
            if (!Gate("rewarded:" + placement)) return;
            if (!Init()) return;
            Debug.Log("ADS_SKIP rewarded :: مسار reflection — التعريف AWLAMI_ADMOB مش مفعّل");
        }

        public static void ShowInterstitial(string placement)
        {
            if (!Gate("interstitial:" + placement)) return;
            if (!Init()) return;
            Debug.Log("ADS_SKIP interstitial :: مسار reflection — التعريف AWLAMI_ADMOB مش مفعّل");
        }

        public static void ShowBanner(string placement)
        {
            if (!Gate("banner:" + placement)) return;
            if (!Init()) return;
            Debug.Log("ADS_SKIP banner :: مسار reflection — التعريف AWLAMI_ADMOB مش مفعّل");
        }

        public static void HideBanner() { }
#endif
    }
}

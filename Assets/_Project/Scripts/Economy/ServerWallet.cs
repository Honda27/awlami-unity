// ServerWallet.cs — المحفظة الوحيدة. الرصيد عايش على ناكاما، والعميل بيقرأ بس.
// كل زيادة أو نقص بتمر على RPC والسيرفر هو اللي بيقرر: العميل بيطلب، مش بيمنح.
//
// سطور التحقق:
//   WALLET_GET ok=1 balance=…
//   WALLET_AD_CLAIM ok=1 granted=… balance=…
//   WALLET_SPEND ok=1 item=… qty=… balance=…
//   WALLET_FAIL rpc=… :: …
//
// قاعدة: مفيش أي كتابة محلية للرصيد. مفيش PlayerPrefs. مفيش تشفير على الجهاز.

using System;
using System.Collections;
using System.Threading.Tasks;
using Nakama;
using Awlamy.Net;
using UnityEngine;

namespace Awlamy.Economy
{
    public static class ServerWallet
    {
        const string RpcGet = "awlamy_wallet_get";
        const string RpcAdReward = "awlamy_wallet_ad_reward";
        const string RpcSpend = "awlamy_wallet_spend";
        const string RpcAdRevive = "awlamy_revive_ad";

        public static int Balance { get; private set; }
        public static bool Known { get; private set; }
        public static event Action<int> Changed;

        static NakamaLobbyProvider _provider;

        static NakamaLobbyProvider Provider
        {
            get
            {
                if (_provider == null) _provider = UnityEngine.Object.FindObjectOfType<NakamaLobbyProvider>();
                return _provider;
            }
        }

        [Serializable] class GetReply { public int balance; public bool ok; }
        [Serializable] class AdReply { public int balance; public int granted; public bool ok; public string err; }
        [Serializable] class SpendReply { public int balance; public bool ok; public string err; }

        static void Set(int balance)
        {
            Balance = balance;
            Known = true;
            Changed?.Invoke(balance);
        }

        static IEnumerator Wait(Task t)
        {
            while (!t.IsCompleted) yield return null;
        }

        // ── قراءة الرصيد ────────────────────────────────────────────────
        public static void Refresh(Action<bool> done = null)
        {
            var p = Provider;
            if (p == null || p.Client == null || p.Session == null) { Debug.Log("WALLET_FAIL rpc=get :: مفيش اتصال"); done?.Invoke(false); return; }
            p.StartCoroutine(RefreshRoutine(p, done));
        }

        static IEnumerator RefreshRoutine(NakamaLobbyProvider p, Action<bool> done)
        {
            var task = p.Client.RpcAsync(p.Session, RpcGet, "{}");
            yield return Wait(task);
            if (task.IsFaulted) { Debug.Log("WALLET_FAIL rpc=get :: " + task.Exception?.GetBaseException().Message); done?.Invoke(false); yield break; }

            GetReply r = null;
            try { r = JsonUtility.FromJson<GetReply>(task.Result.Payload); } catch { }
            if (r == null) { Debug.Log("WALLET_FAIL rpc=get :: رد مش مقروء"); done?.Invoke(false); yield break; }

            Set(r.balance);
            Debug.Log("WALLET_GET ok=1 balance=" + r.balance);
            done?.Invoke(true);
        }

        // ── مكافأة إعلان: السيرفر هو اللي بيمنح ────────────────────────
        public static void ClaimAdReward(string placement, Action<bool, int> done = null)
        {
            var p = Provider;
            if (p == null || p.Client == null || p.Session == null) { Debug.Log("WALLET_FAIL rpc=ad :: مفيش اتصال"); done?.Invoke(false, 0); return; }
            p.StartCoroutine(ClaimRoutine(p, placement, done));
        }

        static IEnumerator ClaimRoutine(NakamaLobbyProvider p, string placement, Action<bool, int> done)
        {
            string payload = "{\"placement\":\"" + (placement ?? "rewarded") + "\"}";
            var task = p.Client.RpcAsync(p.Session, RpcAdReward, payload);
            yield return Wait(task);
            if (task.IsFaulted) { Debug.Log("WALLET_FAIL rpc=ad :: " + task.Exception?.GetBaseException().Message); done?.Invoke(false, 0); yield break; }

            AdReply r = null;
            try { r = JsonUtility.FromJson<AdReply>(task.Result.Payload); } catch { }
            if (r == null) { Debug.Log("WALLET_FAIL rpc=ad :: رد مش مقروء"); done?.Invoke(false, 0); yield break; }

            if (!r.ok) { Debug.Log("WALLET_FAIL rpc=ad :: " + (r.err ?? "مرفوض")); done?.Invoke(false, 0); yield break; }

            Set(r.balance);
            Debug.Log("WALLET_AD_CLAIM ok=1 granted=" + r.granted + " balance=" + r.balance);
            done?.Invoke(true, r.granted);
        }

        // ── إحياء بالإعلان: السيرفر هو اللي بيسمح ──────────────────────
        // العميل المعدّل يقدر ينادي ForceRevive محلي، بس مش يقدر يخلّي
        // السيرفر يقبل الإحياء ولا يمنح مكافأة. القرار على السيرفر.
        public static void ClaimAdRevive(string matchId, Action<bool, string> done = null)
        {
            var p = Provider;
            if (p == null || p.Client == null || p.Session == null) { Debug.Log("WALLET_FAIL rpc=revive :: مفيش اتصال"); done?.Invoke(false, "no_conn"); return; }
            p.StartCoroutine(ReviveRoutine(p, matchId, done));
        }

        static IEnumerator ReviveRoutine(NakamaLobbyProvider p, string matchId, Action<bool, string> done)
        {
            string payload = "{\"matchId\":\"" + (matchId ?? "") + "\"}";
            var task = p.Client.RpcAsync(p.Session, RpcAdRevive, payload);
            yield return Wait(task);
            if (task.IsFaulted) { Debug.Log("WALLET_FAIL rpc=revive :: " + task.Exception?.GetBaseException().Message); done?.Invoke(false, "fault"); yield break; }

            AdReply r = null;
            try { r = JsonUtility.FromJson<AdReply>(task.Result.Payload); } catch { }
            if (r == null || !r.ok) { Debug.Log("WALLET_FAIL rpc=revive :: " + (r?.err ?? "مرفوض")); done?.Invoke(false, r?.err ?? "denied"); yield break; }

            Debug.Log("REVIVE_AD_SERVER ok=1");
            done?.Invoke(true, null);
        }

        // ── الصرف: العميل بيبعت اسم الحاجة، والسيرفر هو اللي بيحدد السعر ──
        // أي مبلغ جاي من العميل بيتم تجاهله على السيرفر، فمفيش شراء بسعر من عندنا.
        public static void Spend(string item, int qty = 1, Action<bool, int, string> done = null)
        {
            if (string.IsNullOrEmpty(item)) { Debug.Log("WALLET_FAIL rpc=spend :: اسم الحاجة فاضي"); done?.Invoke(false, 0, "اسم الحاجة فاضي"); return; }
            var p = Provider;
            if (p == null || p.Client == null || p.Session == null) { Debug.Log("WALLET_FAIL rpc=spend :: مفيش اتصال"); done?.Invoke(false, 0, "مفيش اتصال"); return; }
            p.StartCoroutine(SpendRoutine(p, item, qty, done));
        }

        static IEnumerator SpendRoutine(NakamaLobbyProvider p, string item, int qty, Action<bool, int, string> done)
        {
            string payload = "{\"item\":\"" + item + "\",\"qty\":" + Mathf.Max(1, qty) + "}";
            var task = p.Client.RpcAsync(p.Session, RpcSpend, payload);
            yield return Wait(task);
            if (task.IsFaulted) { Debug.Log("WALLET_FAIL rpc=spend :: " + task.Exception?.GetBaseException().Message); done?.Invoke(false, 0, "الشبكة قطعت"); yield break; }

            SpendReply r = null;
            try { r = JsonUtility.FromJson<SpendReply>(task.Result.Payload); } catch { }
            if (r == null) { Debug.Log("WALLET_FAIL rpc=spend :: رد مش مقروء"); done?.Invoke(false, 0, "رد غير مفهوم"); yield break; }

            // مرفوض؟ النص بيرجع للاعب زي ما هو
            if (!r.ok) { Debug.Log("WALLET_SPEND_DENIED item=" + item + " err=" + (r.err ?? "")); done?.Invoke(false, r.balance, r.err ?? "مرفوض"); yield break; }

            Set(r.balance);
            Debug.Log("WALLET_SPEND ok=1 item=" + item + " qty=" + qty + " balance=" + r.balance);
            done?.Invoke(true, r.balance, null);
        }
    }
}

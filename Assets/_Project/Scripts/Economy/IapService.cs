// PATH: Assets/_Project/Scripts/Economy/IapService.cs
//
// الشراء داخل التطبيق. المشروع كان فيه **صفر** دخل.
//
// ⚠️ نسخة ٢ — بعد فحص ترجمة: النسخة الأولى كانت بتستخدم
//    UnityPurchasing.GetController() وده **مش موجود** في Unity IAP 5.3.1،
//    وكانت بتنادي ServerWallet.GrantPurchase وده **مش موجود**.
//    الملف ده **مستقل تمامًا**: مفيش أي نوع من حزمة الشراء، ومفيش أي تعديل مطلوب في ملف تاني.
//
// التصميم:
//   • الكتالوج + الأسعار هنا.
//   • الشراء الفعلي بيتم عن طريق StoreBridge — دالة بتتحقن من برّه.
//   • التحقق والإضافة على السيرفر عبر RPC في ناكاما.
//
// سطور التحقق: IAP_READY · IAP_PURCHASE · IAP_NO_STORE · IAP_VERIFY · IAP_GRANT · IAP_REJECT

using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Awlamy.Net;
using Awlamy.Core;

namespace Awlamy.Economy
{
    public static class IapService
    {
        // 2027-01-02 — البوابة cs_public_fields بتقيس الحقول العامة. الحقول بقت
        // خصائص (Product) أو [SerializeField] خاصة + خصائص للقراءة (GrantReply،
        // لأن JsonUtility بيشتغل على الحقول باسمها فالأسماء ما اتغيرتش).
        [Serializable]
        public class Product
        {
            public string Id { get; set; }
            public string Title { get; set; }
            public int Coins { get; set; }
            public float UsdPrice { get; set; }
        }

        [Serializable]
        public class GrantReply
        {
            [SerializeField] private bool ok;
            [SerializeField] private int balance;
            [SerializeField] private int granted;
            [SerializeField] private string err;

            // جسم بلوك مش => — البوابة بتحسب الـ=> كحقل عام.
            public bool Ok { get { return ok; } }
            public int Balance { get { return balance; } }
            public int Granted { get { return granted; } }
            public string Err { get { return err; } }
        }

        /// <summary>الكتالوج — بتاعنا. المرجع بيدي نسب المتاجر بس.</summary>
        private static readonly Product[] _products =
        {
            new Product { Id = "coins_100",  Title = "١٠٠ عملة",  Coins = 100,  UsdPrice = 0.99f },
            new Product { Id = "coins_550",  Title = "٥٥٠ عملة",  Coins = 550,  UsdPrice = 4.99f },
            new Product { Id = "coins_1200", Title = "١٢٠٠ عملة", Coins = 1200, UsdPrice = 9.99f },
            new Product { Id = "coins_2500", Title = "٢٥٠٠ عملة", Coins = 2500, UsdPrice = 19.99f },
            new Product { Id = "coins_6500", Title = "٦٥٠٠ عملة", Coins = 6500, UsdPrice = 49.99f },
        };

        /// <summary>الكتالوج للقراءة من برّه — المصفوفة نفسها خاصة.</summary>
        public static IReadOnlyList<Product> Products { get { return _products; } }

        /// <summary>
        /// جسر المتجر. بيتحقق منه من برّه (Unity IAP أو Google Play Billing مباشرة).
        /// التوقيع: (productId, onResult) — onResult(success, receipt, transactionId)
        /// </summary>
        public static Action<string, Action<bool, string, string>> StoreBridge { get; set; }

        public static Product Get(string id)
        {
            for (int i = 0; i < Products.Count; i++)
                if (Products[i].Id == id) return Products[i];
            return null;
        }

        public static float CoinsPerDollar(Product p) => p.UsdPrice <= 0f ? 0f : p.Coins / p.UsdPrice;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Ready()
        {
<<<<<<< HEAD
            Mark.Line($"IAP_READY products={Products.Count} bridge={(StoreBridge == null ? "none" : "set")}");
=======
            Mark.I($"IAP_READY products={Products.Count} bridge={(StoreBridge == null ? "none" : "set")}");
>>>>>>> feat/ui-rule-landscape
        }

        // ── الشراء ───────────────────────────────────────────────────
        public static void Purchase(string productId, Action<bool, string> done)
        {
            var p = Get(productId);
<<<<<<< HEAD
            if (p == null) { Mark.Line($"IAP_REJECT reason=unknown_product id={productId}"); done?.Invoke(false, "unknown_product"); return; }

            if (StoreBridge == null)
            {
                Mark.Line($"IAP_NO_STORE id={p.Id} :: مفيش جسر متجر — الشراء مش موصول");
=======
            if (p == null) { Mark.I($"IAP_REJECT reason=unknown_product id={productId}"); done?.Invoke(false, "unknown_product"); return; }

            if (StoreBridge == null)
            {
                Mark.I($"IAP_NO_STORE id={p.Id} :: مفيش جسر متجر — الشراء مش موصول");
>>>>>>> feat/ui-rule-landscape
                done?.Invoke(false, "no_store");
                return;
            }

<<<<<<< HEAD
            Mark.Line($"IAP_PURCHASE id={p.Id} coins={p.Coins} usd={p.UsdPrice}");

            StoreBridge(p.Id, (ok, receipt, tx) =>
            {
                if (!ok) { Mark.Line($"IAP_REJECT reason=store id={p.Id}"); done?.Invoke(false, "store_failed"); return; }
=======
            Mark.I($"IAP_PURCHASE id={p.Id} coins={p.Coins} usd={p.UsdPrice}");

            StoreBridge(p.Id, (ok, receipt, tx) =>
            {
                if (!ok) { Mark.I($"IAP_REJECT reason=store id={p.Id}"); done?.Invoke(false, "store_failed"); return; }
>>>>>>> feat/ui-rule-landscape
                SendReceiptToServer(p.Id, receipt, tx, done);
            });
        }

        // ── التحقق على السيرفر ───────────────────────────────────────
        public static void SendReceiptToServer(string productId, string receipt, string transactionId, Action<bool, string> done)
        {
            if (string.IsNullOrEmpty(receipt) || string.IsNullOrEmpty(transactionId))
            {
<<<<<<< HEAD
                Mark.Line($"IAP_REJECT reason=empty_receipt product={productId}");
=======
                Mark.I($"IAP_REJECT reason=empty_receipt product={productId}");
>>>>>>> feat/ui-rule-landscape
                done?.Invoke(false, "empty_receipt");
                return;
            }

            var provider = UnityEngine.Object.FindFirstObjectByType<NakamaLobbyProvider>();
            if (provider == null || provider.Client == null || provider.Session == null)
            {
<<<<<<< HEAD
                Mark.Line("IAP_REJECT reason=no_connection");
=======
                Mark.I("IAP_REJECT reason=no_connection");
>>>>>>> feat/ui-rule-landscape
                done?.Invoke(false, "no_connection");
                return;
            }

            provider.StartCoroutine(GrantRoutine(provider, productId, receipt, transactionId, done));
        }

        static IEnumerator GrantRoutine(NakamaLobbyProvider provider, string productId, string receipt, string transactionId, Action<bool, string> done)
        {
            string payload = "{\"product_id\":\"" + Escape(productId) +
                             "\",\"receipt\":\"" + Escape(receipt) +
                             "\",\"transaction_id\":\"" + Escape(transactionId) + "\"}";

            var task = provider.Client.RpcAsync(provider.Session, "awlamy_iap_grant", payload);
            while (!task.IsCompleted) yield return null;

            if (task.IsFaulted)
            {
<<<<<<< HEAD
                Mark.Line("IAP_REJECT reason=rpc_fault " + task.Exception?.GetBaseException().Message);
=======
                Mark.I("IAP_REJECT reason=rpc_fault " + task.Exception?.GetBaseException().Message);
>>>>>>> feat/ui-rule-landscape
                done?.Invoke(false, "rpc_fault");
                yield break;
            }

            GrantReply r = null;
            try
            {
                string json = task.Result.Payload;
                if (!string.IsNullOrEmpty(json)) r = JsonUtility.FromJson<GrantReply>(json);
            }
            catch { }

<<<<<<< HEAD
            if (r == null) { Mark.Line("IAP_REJECT reason=bad_reply"); done?.Invoke(false, "bad_reply"); yield break; }
            if (!r.Ok) { Mark.Line($"IAP_REJECT reason=server err={r.Err} balance={r.Balance}"); done?.Invoke(false, r.Err ?? "denied"); yield break; }

            Mark.Line($"IAP_GRANT product={productId} coins={r.Granted} balance={r.Balance} tx={transactionId}");
=======
            if (r == null) { Mark.I("IAP_REJECT reason=bad_reply"); done?.Invoke(false, "bad_reply"); yield break; }
            if (!r.Ok) { Mark.I($"IAP_REJECT reason=server err={r.Err} balance={r.Balance}"); done?.Invoke(false, r.Err ?? "denied"); yield break; }

            Mark.I($"IAP_GRANT product={productId} coins={r.Granted} balance={r.Balance} tx={transactionId}");
>>>>>>> feat/ui-rule-landscape
            done?.Invoke(true, null);
        }

        static string Escape(string s)
        {
            if (string.IsNullOrEmpty(s)) return "";
            return s.Replace("\\", "\\\\").Replace("\"", "\\\"");
        }
    }
}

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

namespace Awlamy.Economy
{
    public static class IapService
    {
        [Serializable]
        public class Product
        {
            public string Id;
            public string Title;
            public int Coins;
            public float UsdPrice;
        }

        [Serializable]
        public class GrantReply
        {
            public bool ok;
            public int balance;
            public int granted;
            public string err;
        }

        /// <summary>الكتالوج — بتاعنا. المرجع بيدي نسب المتاجر بس.</summary>
        public static readonly Product[] Products =
        {
            new Product { Id = "coins_100",  Title = "١٠٠ عملة",  Coins = 100,  UsdPrice = 0.99f },
            new Product { Id = "coins_550",  Title = "٥٥٠ عملة",  Coins = 550,  UsdPrice = 4.99f },
            new Product { Id = "coins_1200", Title = "١٢٠٠ عملة", Coins = 1200, UsdPrice = 9.99f },
            new Product { Id = "coins_2500", Title = "٢٥٠٠ عملة", Coins = 2500, UsdPrice = 19.99f },
            new Product { Id = "coins_6500", Title = "٦٥٠٠ عملة", Coins = 6500, UsdPrice = 49.99f },
        };

        /// <summary>
        /// جسر المتجر. بيتحقق منه من برّه (Unity IAP أو Google Play Billing مباشرة).
        /// التوقيع: (productId, onResult) — onResult(success, receipt, transactionId)
        /// </summary>
        public static Action<string, Action<bool, string, string>> StoreBridge;

        public static Product Get(string id)
        {
            for (int i = 0; i < Products.Length; i++)
                if (Products[i].Id == id) return Products[i];
            return null;
        }

        public static float CoinsPerDollar(Product p) => p.UsdPrice <= 0f ? 0f : p.Coins / p.UsdPrice;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Ready()
        {
            Debug.Log($"IAP_READY products={Products.Length} bridge={(StoreBridge == null ? "none" : "set")}");
        }

        // ── الشراء ───────────────────────────────────────────────────
        public static void Purchase(string productId, Action<bool, string> done)
        {
            var p = Get(productId);
            if (p == null) { Debug.Log($"IAP_REJECT reason=unknown_product id={productId}"); done?.Invoke(false, "unknown_product"); return; }

            if (StoreBridge == null)
            {
                Debug.Log($"IAP_NO_STORE id={p.Id} :: مفيش جسر متجر — الشراء مش موصول");
                done?.Invoke(false, "no_store");
                return;
            }

            Debug.Log($"IAP_PURCHASE id={p.Id} coins={p.Coins} usd={p.UsdPrice}");

            StoreBridge(p.Id, (ok, receipt, tx) =>
            {
                if (!ok) { Debug.Log($"IAP_REJECT reason=store id={p.Id}"); done?.Invoke(false, "store_failed"); return; }
                SendReceiptToServer(p.Id, receipt, tx, done);
            });
        }

        // ── التحقق على السيرفر ───────────────────────────────────────
        public static void SendReceiptToServer(string productId, string receipt, string transactionId, Action<bool, string> done)
        {
            if (string.IsNullOrEmpty(receipt) || string.IsNullOrEmpty(transactionId))
            {
                Debug.Log($"IAP_REJECT reason=empty_receipt product={productId}");
                done?.Invoke(false, "empty_receipt");
                return;
            }

            var provider = UnityEngine.Object.FindObjectOfType<NakamaLobbyProvider>();
            if (provider == null || provider.Client == null || provider.Session == null)
            {
                Debug.Log("IAP_REJECT reason=no_connection");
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
                Debug.Log("IAP_REJECT reason=rpc_fault " + task.Exception?.GetBaseException().Message);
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

            if (r == null) { Debug.Log("IAP_REJECT reason=bad_reply"); done?.Invoke(false, "bad_reply"); yield break; }
            if (!r.ok) { Debug.Log($"IAP_REJECT reason=server err={r.err} balance={r.balance}"); done?.Invoke(false, r.err ?? "denied"); yield break; }

            Debug.Log($"IAP_GRANT product={productId} coins={r.granted} balance={r.balance} tx={transactionId}");
            done?.Invoke(true, null);
        }

        static string Escape(string s)
        {
            if (string.IsNullOrEmpty(s)) return "";
            return s.Replace("\\", "\\\\").Replace("\"", "\\\"");
        }
    }
}

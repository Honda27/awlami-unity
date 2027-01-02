// PATH: Assets/_Project/Scripts/Economy/IapBridge.cs
// ٢ يناير: StoreBridge كان **مش بيتعيّن في أي مكان** — يعني IapService.Purchase كان
// بيرجع دايمًا reason=no_bridge، والمتجر ميت من أول خطوة. الحزمة com.unity.purchasing 5.3.1
// موجودة في manifest.json ومحدش بيستخدمها. ده الجسر.
//
// سطور القياس: IAP_BRIDGE_READY · IAP_BRIDGE_INIT_FAIL · IAP_BRIDGE_PURCHASE · IAP_BRIDGE_FAIL
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Purchasing;

namespace Awlamy.Economy
{
    public sealed class IapBridge : MonoBehaviour, IDetailedStoreListener
    {
        static IapBridge _instance;
        IStoreController _controller;
        IExtensionProvider _extensions;
        Action<bool, string, string> _pending;
        string _pendingId;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (_instance != null) return;
            var go = new GameObject("IapBridge");
            DontDestroyOnLoad(go);
            _instance = go.AddComponent<IapBridge>();
        }

        void Awake()
        {
            _instance = this;
            IapService.StoreBridge = Buy;      // ← ده اللي كان ناقص
            Debug.Log("IAP_BRIDGE_HOOKED");
            Init();
        }

        void Init()
        {
            var builder = ConfigurationBuilder.Instance(StandardPurchasingModule.Instance());
            for (int i = 0; i < IapService.Products.Count; i++)
            {
                var p = IapService.Products[i];
                builder.AddProduct(p.Id, ProductType.Consumable);
            }
            UnityPurchasing.Initialize(this, builder);
        }

        public void OnInitialized(IStoreController controller, IExtensionProvider extensions)
        {
            _controller = controller;
            _extensions = extensions;
            int n = controller.products != null ? controller.products.all.Length : 0;
            Debug.Log($"IAP_BRIDGE_READY products={n}");
        }

        public void OnInitializeFailed(InitializationFailureReason error)
        {
            Debug.LogError($"IAP_BRIDGE_INIT_FAIL reason={error}");
        }

        public void OnInitializeFailed(InitializationFailureReason error, string message)
        {
            Debug.LogError($"IAP_BRIDGE_INIT_FAIL reason={error} msg={message}");
        }

        /// <summary>اللي IapService بيناديه. التوقيع: (productId, onResult(success, receipt, tx)).</summary>
        void Buy(string productId, Action<bool, string, string> onResult)
        {
            if (_controller == null)
            {
                Debug.Log("IAP_BRIDGE_FAIL reason=not_initialized product=" + productId);
                onResult?.Invoke(false, null, null);
                return;
            }
            var product = _controller.products.WithID(productId);
            if (product == null || !product.availableToPurchase)
            {
                Debug.Log($"IAP_BRIDGE_FAIL reason=unavailable product={productId}");
                onResult?.Invoke(false, null, null);
                return;
            }
            _pending = onResult;
            _pendingId = productId;
            Debug.Log($"IAP_BRIDGE_PURCHASE product={productId}");
            _controller.InitiatePurchase(product);
        }

        public PurchaseProcessingResult ProcessPurchase(PurchaseEventArgs e)
        {
            var receipt = e.purchasedProduct.receipt;
            string tx = "";
            try
            {
                var wrapper = (IAppleConfiguration)null;
                tx = e.purchasedProduct.transactionID ?? "";
            }
            catch { }
            Debug.Log($"IAP_BRIDGE_OK product={e.purchasedProduct.definition.id} tx={tx} receipt_len={(receipt != null ? receipt.Length : 0)}");
            var cb = _pending; _pending = null;
            cb?.Invoke(true, receipt, tx);
            return PurchaseProcessingResult.Complete;
        }

        public void OnPurchaseFailed(Product product, PurchaseFailureReason reason)
        {
            Debug.Log($"IAP_BRIDGE_FAIL product={product?.definition?.id} reason={reason}");
            var cb = _pending; _pending = null;
            cb?.Invoke(false, null, null);
        }

        public void OnPurchaseFailed(Product product, PurchaseFailureDescription description)
        {
            Debug.Log($"IAP_BRIDGE_FAIL product={product?.definition?.id} reason={description.reason} msg={description.message}");
            var cb = _pending; _pending = null;
            cb?.Invoke(false, null, null);
        }
    }
}

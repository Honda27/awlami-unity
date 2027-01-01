// EosConfig.cs — كل إعدادات EOS في أصل واحد (ScriptableObject) بيتحط في الـInspector،
// مش مدفون في الكود. أول ما حساب Epic ييجي، الإدخال هنا وبس ومفيش أي تعديل كود.
//
// مش موجود هنا عن قصد: ClientSecret. أي سر في بيلد العميل بيتفك بالـdecompiler،
// وEOS نفسها بتنصح إن العميل يستخدم Device Code / Account Portal أو توكن من سيرفر،
// مش ClientSecret. لو احتاجناه يوم ما، مكانه سيرفر مش ScriptableObject في الريبو.
using UnityEngine;

namespace Awlamy.Net
{
    [CreateAssetMenu(fileName = "EosConfig", menuName = "Awlamy/EOS Config")]
    public class EosConfig : ScriptableObject
    {
        [Header("Epic Online Services — من Epic Dev Portal")]
        [Tooltip("ProductId")]
        public string productId = "";
        [Tooltip("SandboxId")]
        public string sandboxId = "";
        [Tooltip("DeploymentId")]
        public string deploymentId = "";
        [Tooltip("ClientId")]
        public string clientId = "";

        [Header("التشغيل")]
        [Tooltip("اسم سوكيت EOS P2P — نص عادي مش سر، بيتكتب مرة وبيفضل")]
        public string p2pSocketName = "awlamy";
        [Tooltip("أقصى عدد لاعبين في الغرفة")]
        public int maxPlayers = 100;   // ١-١: رقم واحد للمشروع كله

        public bool IsComplete =>
            !string.IsNullOrEmpty(productId) && !string.IsNullOrEmpty(sandboxId) &&
            !string.IsNullOrEmpty(deploymentId) && !string.IsNullOrEmpty(clientId) &&
            !string.IsNullOrEmpty(p2pSocketName);

        // رسالة واحدة واضحة بدل ما اللعبة تفشل بصمت
        public string MissingFields()
        {
            var m = "";
            if (string.IsNullOrEmpty(productId)) m += "productId ";
            if (string.IsNullOrEmpty(sandboxId)) m += "sandboxId ";
            if (string.IsNullOrEmpty(deploymentId)) m += "deploymentId ";
            if (string.IsNullOrEmpty(clientId)) m += "clientId ";
            if (string.IsNullOrEmpty(p2pSocketName)) m += "p2pSocketName ";
            return m.Trim();
        }
    }
}

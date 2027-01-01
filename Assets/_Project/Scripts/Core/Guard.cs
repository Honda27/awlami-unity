using UnityEngine;

/// <summary>
/// بديل `Instance?.` اللي بيسكت: بيسجّل تحذير لما السينجلتون مش موجود، وبعدها بيكمّل بنفس
/// السلوك (null). الهدف إن أي نداء ضاع ما يضيعش من غير أثر في اللوج.
/// </summary>
public static class Guard
{
    public static T Or<T>(T instance, string what) where T : class
    {
        if (instance == null)
            Debug.LogWarning("[Missing] " + what + " = null — النداء اتجاهل");
        return instance;
    }
}

// PATH: Assets/_Project/Scripts/Interfaces/IDataService.cs
// الواجهة اتغيّرت بعد مراجعة ٢ يناير: التحميل بيرجّع البيانات فعلًا، والتقرير بياخد رقم الماتش.
// التغييرين دول هم إصلاح العيبين ٧ و٨ في المراجعة.

using System;

public interface IDataService
{
    /// <summary>حفظ اسم اللاعب. النتيجة مش بتتمرر من هنا — السيرفر بيحسبها.</summary>
    void SavePlayerData(PlayerData data, Action onSuccess, Action onFail);

    /// <summary>تحميل الملف. بيرجّع البيانات نفسها — null لو مفيش حفظ سابق.</summary>
    void LoadPlayerData(string playerId, Action<PlayerData> onSuccess, Action onFail);

    /// <summary>
    /// تقرير نتيجة ماتش. <paramref name="matchId"/> إجباري عمليًا:
    /// من غيره حماية التكرار على السيرفر بتبقى نافذة ٣٠ ثانية بس.
    /// </summary>
    /// <param name="place">المركز وقت النهاية — من ١ لـ١٠٠. برّه المدى = السيرفر يرفض الماتش كله.</param>
    /// <param name="minutes">مدة الماتش بالدقايق — من ٠ لـ٣٠. برّه المدى = رفض.</param>
    void UpdateScoreAfterMatch(string playerId, string matchId, int kills, int deaths, int score, bool won,
                               int place, int minutes,
                               Action onSuccess, Action onFail);
}

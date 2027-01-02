// PATH: Assets/_Project/Scripts/Interfaces/ILeaderboardService.cs
// الواجهة اتغيّرت بعد مراجعة ٢ يناير: UpdateEntry اتشالت.
// السبب (عيب ٦): كانت بتبعت الإجمالي كأنه نتيجة ماتش، فلو اتنادت مع UpdateScoreAfterMatch
// النقاط بتتضاعف. دخول اللوحة بقى من مسار واحد بس — awlamy_score_report.

using System;
using System.Collections.Generic;

public interface ILeaderboardService
{
    /// <summary>قراءة أعلى اللاعبين. القراءة بس — مفيش كتابة من هنا.</summary>
    void GetTopPlayers(int count, Action<List<LeaderboardEntry>> onSuccess, Action onFail);
}

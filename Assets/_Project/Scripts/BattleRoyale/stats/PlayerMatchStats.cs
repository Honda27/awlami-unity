// PlayerMatchStats.cs — إحصاءات لاعب واحد في ماتش واحد. الحقول بالحرف من المواصفة.
// Kills/Deaths مش هنا؟ موجودين في ScoreManager.PlayerMatchData — والمواصفة قالت ما يتكرروش،
// فبنسجّلهم هنا كمرجع للعرض بس ومصدرهم يفضل ScoreManager.
using System;

[Serializable]
public struct PlayerMatchStats
{
    public string PlayerId;
    public float DamageDealt;
    public float DamageTaken;
    public int Kills;
    public int Deaths;
    public int Placement;
    public float SurvivalSeconds;
    public int ShotsFired;
    public int ShotsHit;
    public float DistanceMeters;

    public float Accuracy => ShotsFired <= 0 ? 0f : (float)ShotsHit / ShotsFired;

    public override string ToString()
        => $"PlayerMatchStats({PlayerId} dmg={DamageDealt}/{DamageTaken} kills={Kills} place={Placement} " +
           $"surv={SurvivalSeconds:F0}s shots={ShotsHit}/{ShotsFired} acc={Accuracy:P0} dist={DistanceMeters:F0}m)";
}

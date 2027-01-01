// ServerClock.cs — وقت واحد من السيرفر. أي منطق يومي/أسبوعي بيعتمد عليه.
using System;
using Nakama;
using UnityEngine;

public static class ServerClock
{
    private const long MaxOffsetMs = 14L * 24 * 60 * 60 * 1000;
    private const float ResyncSeconds = 600f;

    public static bool IsSynced { get; private set; }
    public static long OffsetMs { get; private set; }

    public static DateTime UtcNow => DateTime.UtcNow.AddMilliseconds(OffsetMs);

    public static event Action OnSynced;

    private static bool _syncing;
    private static float _nextResync = -1f;

    public static async void Sync(IClient client)
    {
        if (client == null) { Debug.Log("SERVERCLOCK_REJECT reason=no_client"); return; }
        if (_syncing) return;
        _syncing = true;

        try
        {
#if AWLAMI_NAKAMA_TIME_API
            ITime t = await client.TimeAsync();
            long offset = (long)(t.Time.ToUniversalTime() - DateTime.UtcNow).TotalMilliseconds;

            if (Math.Abs(offset) > MaxOffsetMs)
            {
                Debug.Log($"SERVERCLOCK_REJECT reason=offset_too_big offset={offset}ms server={t.Time:O}");
                return;
            }

            OffsetMs = offset;
            IsSynced = true;
            _nextResync = Time.realtimeSinceStartup + ResyncSeconds;
            Debug.Log($"SERVERCLOCK_SYNCED offset={offset}ms server_utc={t.Time:O} unix={t.UnixTime}");
            OnSynced?.Invoke();
#else
            // Nakama 3.x مفيش فيه TimeAsync ولا ITime (اتأكد من IClient بتاع nakama-dotnet v3: مفيش أي ميثود وقت).
            // مفيش مصدر وقت سيرفر غير ده، فالمزامنة متوقفة لحد ما يبقى فيه RPC على السيرفر بيرجّع الوقت.
            Debug.Log("SERVERCLOCK_REJECT reason=no_time_api :: Nakama 3.x مالوش TimeAsync/ITime");
#endif
        }
        catch (Exception e)
        {
            Debug.Log($"SERVERCLOCK_REJECT reason=request_failed err={e.GetType().Name}");
        }
        finally
        {
            _syncing = false;
        }
    }

    public static void Tick(IClient client)
    {
        if (_nextResync < 0f || Time.realtimeSinceStartup < _nextResync) return;
        _nextResync = Time.realtimeSinceStartup + ResyncSeconds;
        Debug.Log("SERVERCLOCK_RESYNC");
        Sync(client);
    }

    public static string DailyKey(DateTime utc) => utc.ToString("yyyy-MM-dd");

    public static string WeeklyKey(DateTime utc)
    {
        var cal = System.Globalization.CultureInfo.InvariantCulture.Calendar;
        int week = cal.GetWeekOfYear(utc, System.Globalization.CalendarWeekRule.FirstFourDayWeek, DayOfWeek.Monday);
        return $"{utc.Year}-W{week:00}";
    }
}

// SceneGate.cs — اسم مشهد الأرينا في مكان واحد بدل StartsWith مكرر في كل ملف.
public static class SceneGate
{
    public const string ArenaPrefix = "Arena";

    public static bool IsArena(string sceneName)
    {
        return !string.IsNullOrEmpty(sceneName) &&
               sceneName.StartsWith(ArenaPrefix, System.StringComparison.Ordinal);
    }
}

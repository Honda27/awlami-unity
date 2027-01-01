using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace LRT.Smith.Loot.Editor
{
    public class LootSimulatorWindow : EditorWindow
    {
        private ScriptableObject tableAsset;
        private ScriptableObject systemAsset;
        private int playerCount = 200;
        private int killCount = 200;

        private Dictionary<string, int> rarityCounts = new();
        private Dictionary<string, int> itemCounts = new();
        private Dictionary<int, int> dropCountCounts = new();
        private int totalItems;
        private float maxAverageDropCount;
        private float minAverageDropCount;
        private int lowestRarestCount;
        private int highestRarestCount;
        private bool hasResults;

        private Vector2 scrollPosition;

        [MenuItem("Smith/Loot Simulator")]
        public static void Open()
        {
            var wizard = GetWindow<LootSimulatorWindow>("Loot Simulator");
            wizard.titleContent = new GUIContent("Loot Simulator", EditorGUIUtility.IconContent("Asset Store").image);

        }

        public static void OpenWithTable(ILootTable table)
        {
            var window = GetWindow<LootSimulatorWindow>("Loot Simulator");
            window.tableAsset = table as ScriptableObject;
        }

        private void OnGUI()
        {
            EditorGUILayout.LabelField("Loot Simulator", EditorStyles.boldLabel);
            EditorGUILayout.Space();

            tableAsset = (ScriptableObject)EditorGUILayout.ObjectField(
                "Loot Table", tableAsset, typeof(ScriptableObject), false);

            systemAsset = (ScriptableObject)EditorGUILayout.ObjectField(
                "Loot System", systemAsset, typeof(ScriptableObject), false);

            playerCount = EditorGUILayout.IntField("Player Count", playerCount);
            killCount = EditorGUILayout.IntField("Kill Count", killCount);

            EditorGUILayout.Space();

            GUI.enabled = tableAsset is ILootTable && systemAsset is ILootSystem;
            if (GUILayout.Button("Run Simulation"))
            {
                RunSimulation();
            }
            GUI.enabled = true;

            if (!hasResults) return;

            using (var scroll = new EditorGUILayout.ScrollViewScope(scrollPosition, false, false))
            {
                EditorGUILayout.Space();
                EditorGUILayout.LabelField($"Rarity Distribution ({killCount} rolls, {totalItems} items total)", EditorStyles.boldLabel);
                DrawBarChart(rarityCounts, totalItems);
                EditorGUILayout.LabelField($"Rarest min count: {lowestRarestCount}", EditorStyles.boldLabel);
                EditorGUILayout.LabelField($"Rarest max count: {highestRarestCount}", EditorStyles.boldLabel);

                EditorGUILayout.Space();
                EditorGUILayout.LabelField("Item Distribution", EditorStyles.boldLabel);
                DrawBarChart(itemCounts, totalItems);

                EditorGUILayout.Space();
                EditorGUILayout.LabelField("Drop Count Distribution", EditorStyles.boldLabel);
                var countLabels = dropCountCounts.ToDictionary(kv => $"{kv.Key} item(s)", kv => kv.Value);
                DrawBarChart(countLabels, killCount * playerCount);

                EditorGUILayout.Space();
                EditorGUILayout.LabelField($"Average min drop: {minAverageDropCount:N2}", EditorStyles.boldLabel);
                EditorGUILayout.LabelField($"Average max drop: {maxAverageDropCount:N2}", EditorStyles.boldLabel);

                scrollPosition = scroll.scrollPosition;
            }
        }

        private void RunSimulation()
        {
            var table = tableAsset as ILootTable;
            var system = systemAsset as ILootSystem;
            if (table == null || system == null) return;

            var rarest = LootSystemExtensions.FetchAvailableRarity(table.LootEntries).Lowest(r => r.Weight);

            rarityCounts = new Dictionary<string, int>();
            itemCounts = new Dictionary<string, int>();
            dropCountCounts = new Dictionary<int, int>();
            totalItems = 0;
            lowestRarestCount = int.MaxValue;
            highestRarestCount = int.MinValue;
            maxAverageDropCount = float.MinValue;
            minAverageDropCount = float.MaxValue;

            for (int i = 0; i < playerCount; i++)
            {
                system.ResetState(system.DefaultState);

                List<int> dropsCounts = new List<int>();
                int currentRarestCount = 0;

                for (int j = 0; j < killCount; j++)
                {
                    var result = system.Resolve<IRarityOwner>(table, system.DefaultState);
                    int count = result.items?.Count ?? 0;

                    dropCountCounts.TryGetValue(count, out int dc);
                    dropCountCounts[count] = dc + 1;

                    foreach (IRarityOwner held in result.items)
                    {
                        totalItems++;

                        string rarityName = held.Rarity != null ? held.Rarity.Id : "Unknown";
                        rarityCounts.TryGetValue(rarityName, out int rc);
                        rarityCounts[rarityName] = rc + 1;

                        string itemName = held != null ? held.ToString() : "Unknown";
                        itemCounts.TryGetValue(itemName, out int ic);
                        itemCounts[itemName] = ic + 1;

                        if (held.Rarity != null && held.Rarity.Id == rarest.Id)
                            currentRarestCount++;
                    }

                    dropsCounts.Add(count);
                }

                var average = (float)dropsCounts.Average();
                lowestRarestCount = Mathf.Min(lowestRarestCount, currentRarestCount);
                highestRarestCount = Mathf.Max(highestRarestCount, currentRarestCount);
                minAverageDropCount = Mathf.Min(minAverageDropCount, average);
                maxAverageDropCount = Mathf.Max(maxAverageDropCount, average);
            }

            hasResults = true;
        }

        private void DrawBarChart(Dictionary<string, int> data, int total)
        {
            if (total <= 0) return;

            foreach (var kv in data.OrderByDescending(kv => kv.Value))
            {
                float pct = (float)kv.Value / total * 100f;

                Rect rect = EditorGUILayout.GetControlRect(false, EditorGUIUtility.singleLineHeight);
                float barWidth = rect.width * 0.6f * (pct / 100f);

                EditorGUI.LabelField(new Rect(rect.x, rect.y, rect.width * 0.3f, rect.height), kv.Key);
                EditorGUI.DrawRect(new Rect(rect.x + rect.width * 0.3f, rect.y + 2, barWidth, rect.height - 4), new Color(0.3f, 0.6f, 0.9f));
                EditorGUI.LabelField(new Rect(rect.x + rect.width * 0.3f + barWidth + 4, rect.y, rect.width * 0.3f, rect.height), $"{pct:0.0}% ({kv.Value})");
            }
        }
    }
}

internal static class LinqExtensions
{
    /// <summary>
    /// Returns the element with the lowest value for the given selector.
    /// </summary>
    public static TSource Lowest<TSource, TKey>(this IEnumerable<TSource> source, Func<TSource, TKey> selector) where TKey : IComparable<TKey>
    {
        if (source == null) throw new ArgumentNullException(nameof(source));
        if (selector == null) throw new ArgumentNullException(nameof(selector));

        TSource lowest = default;
        TKey lowestKey = default;
        bool hasValue = false;

        foreach (var element in source)
        {
            TKey key = selector(element);
            if (!hasValue || key.CompareTo(lowestKey) < 0)
            {
                lowest = element;
                lowestKey = key;
                hasValue = true;
            }
        }

        if (!hasValue)
            throw new InvalidOperationException("Sequence contains no elements.");

        return lowest;
    }

    /// <summary>
    /// Returns the element with the lowest value for the given selector,
    /// or default if the sequence is empty.
    /// </summary>
    public static TSource LowestOrDefault<TSource, TKey>(
        this IEnumerable<TSource> source,
        Func<TSource, TKey> selector)
        where TKey : IComparable<TKey>
    {
        if (source == null) throw new ArgumentNullException(nameof(source));
        if (selector == null) throw new ArgumentNullException(nameof(selector));

        TSource lowest = default;
        TKey lowestKey = default;
        bool hasValue = false;

        foreach (var element in source)
        {
            TKey key = selector(element);
            if (!hasValue || key.CompareTo(lowestKey) < 0)
            {
                lowest = element;
                lowestKey = key;
                hasValue = true;
            }
        }

        return lowest;
    }
}
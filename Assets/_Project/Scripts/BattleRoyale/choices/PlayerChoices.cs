using System;
using System.Collections.Generic;

namespace Awlamy.BattleRoyale.Choices
{
    public enum ChoiceSystem { Character, Loadout, Weapon, Map, Team, DropPoint, Vehicle, Revive, Loot }

    public sealed class ChoiceOption
    {
        public string Id;
        public string Label;
        public bool Available;
    }

    /// <summary>
    /// One place where the player decides something. `ChangeableInMatch` is the whole point:
    /// a choice the player can only make in the lobby is worth less than one they can change
    /// without leaving the match.
    /// </summary>
    public sealed class ChoicePoint
    {
        public ChoiceSystem System;
        public string Id;
        public string Label;
        public bool ChangeableInMatch;
        public readonly List<ChoiceOption> Options = new List<ChoiceOption>();
        public string Selected;

        public bool Select(string optionId, bool inMatch)
        {
            if (inMatch && !ChangeableInMatch) return false;
            var option = Options.Find(o => o.Id == optionId);
            if (option == null || !option.Available) return false;
            Selected = optionId;
            return true;
        }
    }

    /// <summary>Registry of everything the player can choose, so the count is measurable, not a claim.</summary>
    public sealed class PlayerChoices
    {
        readonly List<ChoicePoint> _points = new List<ChoicePoint>();

        public IReadOnlyList<ChoicePoint> Points => _points;

        public ChoicePoint Add(ChoiceSystem system, string id, string label, bool changeableInMatch, params string[] options)
        {
            var point = new ChoicePoint { System = system, Id = id, Label = label, ChangeableInMatch = changeableInMatch };
            foreach (var o in options) point.Options.Add(new ChoiceOption { Id = o, Label = o, Available = true });
            _points.Add(point);
            return point;
        }

        public int TotalChoices => _points.Count;
        public int ChangeableInMatch => _points.FindAll(p => p.ChangeableInMatch).Count;
        public int OptionsAvailable => Sum(o => o.Options.Count);
        public int OptionsAvailableInMatch => Sum(p => p.ChangeableInMatch ? p.Options.Count : 0);

        public int CountFor(ChoiceSystem system) => _points.FindAll(p => p.System == system).Count;

        int Sum(Func<ChoicePoint, int> f)
        {
            int total = 0;
            foreach (var p in _points) total += f(p);
            return total;
        }

        /// <summary>Default battle-royale surface: what the player controls and where.</summary>
        public static PlayerChoices CreateDefault()
        {
            var c = new PlayerChoices();

            c.Add(ChoiceSystem.Character, "character", "Character", true, "ranger", "medic", "scout");
            c.Add(ChoiceSystem.Loadout, "primary", "Primary weapon", true, "ar", "smg", "shotgun", "sniper");
            c.Add(ChoiceSystem.Loadout, "secondary", "Secondary weapon", true, "pistol", "smg", "shotgun");
            c.Add(ChoiceSystem.Loadout, "armor", "Armor", true, "none", "lvl1", "lvl2", "lvl3");
            c.Add(ChoiceSystem.Loadout, "backpack", "Backpack", true, "none", "lvl1", "lvl2", "lvl3");
            c.Add(ChoiceSystem.Loot, "pickup", "Pick up loot", true, "auto", "manual");
            c.Add(ChoiceSystem.Weapon, "attachments", "Weapon attachments", true, "scope", "mag", "grip", "muzzle");
            c.Add(ChoiceSystem.Map, "map", "Map", false, "arena01", "island");
            c.Add(ChoiceSystem.Team, "squad", "Squad", false, "solo", "duo", "squad");
            c.Add(ChoiceSystem.Team, "mates", "Squad mates", false, "auto-fill", "friends");
            c.Add(ChoiceSystem.DropPoint, "jump", "Jump point", true, "plane-path");
            c.Add(ChoiceSystem.Vehicle, "seat", "Vehicle seat", true, "driver", "passenger");
            c.Add(ChoiceSystem.Revive, "revive", "Revive a teammate", true, "hold", "ignore");

            return c;
        }
    }
}

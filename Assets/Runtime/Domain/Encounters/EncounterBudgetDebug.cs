using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Encounters
{
    /// <summary>
    /// One enemy the open wave bought from the catalog.
    /// </summary>
    public readonly struct EncounterBudgetPick
    {
        public EncounterBudgetPick(string name, int cost, int priority, bool elite)
        {
            this.Name = name;
            this.Cost = cost;
            this.Priority = priority;
            this.Elite = elite;
        }

        public string Name { get; }

        public int Cost { get; }

        public int Priority { get; }

        public bool Elite { get; }
    }

    /// <summary>
    /// Live encounter a debug overlay can draw. Directors fill one of these each frame.
    /// </summary>
    public sealed class EncounterBudgetDebugSnapshot
    {
        public string RoomId;
        public string Kind;
        public bool Armed;
        public bool Cleared;
        public bool Endless;
        public bool Waiting;
        public bool EliteRoom;
        public int WalletCurrent;
        public int WalletCeiling;
        public int WaveIndex;
        public int WaveCount;
        public int Loop;
        public int OpenedBudget;
        public int SlotBudget;
        public int Spent;
        public int Remainder;
        public int Cap;
        public int PointCount;
        public int Alive;
        public int RoomMaximum;
        public string FormationName;
        public float Telegraph;
        public readonly List<int> Budgets = new List<int>();
        public readonly List<bool> RemainderWaves = new List<bool>();
        public readonly List<EncounterBudgetPick> Picks = new List<EncounterBudgetPick>();
        public readonly List<Vector3> Chosen = new List<Vector3>();
        public readonly List<Vector3> Candidates = new List<Vector3>();

        public void Clear()
        {
            this.RoomId = null;
            this.Kind = null;
            this.Armed = false;
            this.Cleared = false;
            this.Endless = false;
            this.Waiting = false;
            this.EliteRoom = false;
            this.WalletCurrent = 0;
            this.WalletCeiling = 0;
            this.WaveIndex = -1;
            this.WaveCount = 0;
            this.Loop = 0;
            this.OpenedBudget = -1;
            this.SlotBudget = 0;
            this.Spent = 0;
            this.Remainder = 0;
            this.Cap = 0;
            this.PointCount = 0;
            this.Alive = 0;
            this.RoomMaximum = 0;
            this.FormationName = null;
            this.Telegraph = 0f;
            this.Budgets.Clear();
            this.RemainderWaves.Clear();
            this.Picks.Clear();
            this.Chosen.Clear();
            this.Candidates.Clear();
        }
    }

    /// <summary>
    /// An encounter the budget overlay can follow.
    /// </summary>
    public interface IEncounterBudgetDebugSource
    {
        string RoomId { get; }

        bool HasBegun { get; }

        bool IsCleared { get; }

        void CopyBudgetDebug(EncounterBudgetDebugSnapshot snapshot);
    }

    /// <summary>
    /// Explains a planned wave in the same order the planner spends the budget.
    /// </summary>
    public static class EncounterBudgetDebug
    {
        public static void Describe(
            IReadOnlyList<SpawnTableEntry> entries,
            int budget,
            GameObject[] planned,
            List<EncounterBudgetPick> picks,
            out int spent,
            out int remainder,
            Func<GameObject, bool> isElite = null)
        {
            picks?.Clear();
            var spentTotal = 0;
            if (planned != null)
            {
                for (var i = 0; i < planned.Length; i++)
                {
                    Lookup(entries, planned[i], out var cost, out var priority);
                    var counted = cost > 0 ? cost : 0;
                    var elite = planned[i] != null && isElite != null && isElite(planned[i]);
                    picks?.Add(new EncounterBudgetPick(
                        planned[i] != null ? planned[i].name : "missing",
                        counted,
                        priority,
                        elite));
                    spentTotal += counted;
                }
            }

            spent = spentTotal;
            var offered = budget > 0 ? budget : 0;
            remainder = spentTotal >= offered ? 0 : offered - spentTotal;
        }

        /// <summary>
        /// Prefers the fight in the room the player is in. A live fight elsewhere is next.
        /// </summary>
        public static IEncounterBudgetDebugSource Choose(
            string activeRoomId,
            IReadOnlyList<IEncounterBudgetDebugSource> sources)
        {
            if (sources == null)
            {
                return null;
            }

            IEncounterBudgetDebugSource roomMatch = null;
            IEncounterBudgetDebugSource live = null;
            for (var i = 0; i < sources.Count; i++)
            {
                var source = sources[i];
                if (source == null)
                {
                    continue;
                }

                var inRoom = !string.IsNullOrEmpty(activeRoomId)
                    && string.Equals(source.RoomId, activeRoomId, System.StringComparison.OrdinalIgnoreCase);
                var fighting = source.HasBegun && !source.IsCleared;
                if (inRoom && fighting)
                {
                    return source;
                }

                if (inRoom && roomMatch == null)
                {
                    roomMatch = source;
                }

                if (fighting && live == null)
                {
                    live = source;
                }
            }

            return roomMatch ?? live;
        }

        public static string Format(EncounterBudgetDebugSnapshot snapshot)
        {
            if (snapshot == null)
            {
                return string.Empty;
            }

            var text = new StringBuilder();
            text.Append(snapshot.WalletCurrent);
            text.Append('/');
            text.Append(snapshot.WalletCeiling);
            text.Append('\n');
            if (snapshot.RoomMaximum > 0)
            {
                text.Append("room max ");
                text.Append(snapshot.RoomMaximum);
                text.Append('\n');
            }
            text.Append(string.IsNullOrEmpty(snapshot.RoomId) ? "Encounter" : snapshot.RoomId);
            text.Append("  ");
            text.Append(string.IsNullOrEmpty(snapshot.Kind) ? "encounter" : snapshot.Kind);
            text.Append('\n');

            if (!snapshot.Armed)
            {
                text.Append("not armed\n");
            }
            else if (snapshot.WaveCount > 0 && snapshot.WaveIndex >= 0)
            {
                text.Append("wave ");
                text.Append(snapshot.WaveIndex + 1);
                text.Append('/');
                text.Append(snapshot.WaveCount);
                if (snapshot.Endless)
                {
                    text.Append("  loop ");
                    text.Append(snapshot.Loop + 1);
                }

                text.Append('\n');
            }

            if (!string.IsNullOrEmpty(snapshot.FormationName))
            {
                text.Append("formation ");
                text.Append(snapshot.FormationName);
                text.Append('\n');
            }

            if (snapshot.OpenedBudget >= 0)
            {
                if (snapshot.OpenedBudget != snapshot.SlotBudget)
                {
                    text.Append("opened budget ");
                    text.Append(snapshot.OpenedBudget);
                    text.Append("  ceiling ");
                    text.Append(snapshot.SlotBudget);
                }
                else
                {
                    text.Append("budget ");
                    text.Append(snapshot.OpenedBudget);
                }

                text.Append("  cap ");
                text.Append(snapshot.Cap);
                text.Append('/');
                text.Append(snapshot.PointCount);
                text.Append('\n');
            }
            else
            {
                text.Append("cap ");
                text.Append(snapshot.Cap);
                text.Append('/');
                text.Append(snapshot.PointCount);
                text.Append('\n');
            }

            AppendPicks(text, snapshot.Picks);
            if (snapshot.Picks.Count > 0)
            {
                text.Append("spent ");
                text.Append(snapshot.Spent);
                text.Append("  left ");
                text.Append(snapshot.Remainder);
                text.Append("  alive ");
                text.Append(snapshot.Alive);
                text.Append('\n');
            }

            if (snapshot.Armed)
            {
                if (snapshot.Cleared)
                {
                    text.Append("cleared\n");
                }
                else if (snapshot.Waiting)
                {
                    text.Append("telegraph ");
                    text.Append(snapshot.Telegraph.ToString("0.00"));
                    text.Append('\n');
                }
            }

            AppendBudgets(text, snapshot);
            return text.ToString();
        }

        private static void AppendPicks(StringBuilder text, List<EncounterBudgetPick> picks)
        {
            if (picks == null || picks.Count == 0)
            {
                return;
            }

            var index = 0;
            while (index < picks.Count)
            {
                var pick = picks[index];
                var count = 1;
                while (index + count < picks.Count && SamePick(picks[index + count], pick))
                {
                    count++;
                }

                text.Append(pick.Name);
                if (count > 1)
                {
                    text.Append(" x");
                    text.Append(count);
                }

                if (pick.Elite)
                {
                    text.Append("  elite");
                }

                text.Append("  cost ");
                text.Append(pick.Cost);
                text.Append('\n');
                index += count;
            }
        }

        private static void AppendBudgets(StringBuilder text, EncounterBudgetDebugSnapshot snapshot)
        {
            if (snapshot.Budgets.Count == 0)
            {
                return;
            }

            text.Append("budgets");
            for (var i = 0; i < snapshot.Budgets.Count; i++)
            {
                var mark = snapshot.Armed && i == snapshot.WaveIndex;
                text.Append(mark ? " [" : " ");
                var remainder = i < snapshot.RemainderWaves.Count && snapshot.RemainderWaves[i];
                text.Append(remainder ? "rest" : snapshot.Budgets[i].ToString());
                if (mark)
                {
                    text.Append(']');
                }
            }

            text.Append('\n');
        }

        private static bool SamePick(EncounterBudgetPick candidate, EncounterBudgetPick pick)
        {
            return candidate.Elite == pick.Elite
                && candidate.Priority == pick.Priority
                && candidate.Cost == pick.Cost
                && string.Equals(candidate.Name, pick.Name, System.StringComparison.Ordinal);
        }

        private static void Lookup(
            IReadOnlyList<SpawnTableEntry> entries,
            GameObject prefab,
            out int cost,
            out int priority)
        {
            cost = 0;
            priority = 0;
            if (entries == null || prefab == null)
            {
                return;
            }

            for (var i = 0; i < entries.Count; i++)
            {
                if (entries[i].Prefab == prefab)
                {
                    cost = entries[i].Cost;
                    priority = entries[i].Priority;
                    return;
                }
            }
        }
    }
}

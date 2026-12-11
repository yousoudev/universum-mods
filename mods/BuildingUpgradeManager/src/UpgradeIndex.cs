using System;
using System.Collections.Generic;
using Game.Actors.Planet;
using Game.Actors.Urban.Buildings;
using Game.Configs;
using Game.Research;
using Game.Services;
using UnityEngine;
using MaterialType = Game.Configs.ResourceConfig.ResourceType;

namespace UniversumMods.BuildingUpgrades
{
    internal sealed class UpgradeEntry
    {
        internal readonly BuildingActor Building;
        internal readonly int Level;
        internal readonly string TypeName;
        internal readonly Sprite Icon;
        internal readonly SortedDictionary<MaterialType, long> Costs = new SortedDictionary<MaterialType, long>();

        internal UpgradeEntry(BuildingActor building)
        {
            Building = building;
            Level = building.Level;
            var current = building.GetStats<BuildingStatSheet>();
            TypeName = building.Config.GetCurrentLevelStats<BuildingStatSheet>(0).Name();
            Icon = current.icon;
            var next = building.Config.GetCurrentLevelStats<BuildingStatSheet>(Level + 1);
            var resources = next is MultipartStatsSheet multipart
                ? multipart.GetUpgradeResources(((MultipartBuildingActor)building).BuildingLength())
                : next.GetUpgradeResources();
            foreach (var resource in resources)
            {
                Costs.TryGetValue(resource.Type, out long previous);
                Costs[resource.Type] = previous + resource.Quantity;
            }
        }

        internal static bool Eligible(BuildingActor building, PlanetActor planet) =>
            building != null && planet != null && building.Planet == planet && !building.isExileBuilding &&
            building.IsAlive && !building.IsDestroyed && building.Config &&
            building.GetBuildingType() != BuildingConfig.Data.Type.EvolutionTower && building.IsBuildingReadyForUpgrade();
    }

    internal sealed class UpgradeIndex : IDisposable
    {
        internal readonly PlanetActor Planet;
        internal readonly SortedDictionary<MaterialType, long> Totals = new SortedDictionary<MaterialType, long>();
        internal readonly List<UpgradeEntry> Rows = new List<UpgradeEntry>();
        internal int Revision { get; private set; }
        readonly GameInfo game;
        readonly ResearchController research;
        readonly Dictionary<BuildingActor, UpgradeEntry> entries = new Dictionary<BuildingActor, UpgradeEntry>();
        readonly HashSet<BuildingActor> present = new HashSet<BuildingActor>();
        readonly List<BuildingActor> removed = new List<BuildingActor>();
        readonly HashSet<BuildingActor> pending = new HashSet<BuildingActor>();
        float nextScan;
        bool changed;
        bool rescanCosts;

        internal UpgradeIndex(PlanetActor planet, GameInfo game)
        {
            Planet = planet;
            this.game = game;
            research = planet.ResearchController;
            game.OnBuildingPlaced += BuildingChanged;
            game.OnBuildingFinished += BuildingChanged;
            game.OnBuildingDestroyed += BuildingChanged;
            game.OnBuildingUpgraded += BuildingChanged;
            if (research != null) research.OnResearchCompleted += ResearchChanged;
        }

        void BuildingChanged(BuildingActor building)
        {
            // Events may fire before registration or removal finishes.
            if (building?.Planet == Planet) pending.Add(building);
        }

        void ResearchChanged(Perk perk)
        {
            nextScan = 0;
            rescanCosts = true;
        }

        internal void Tick(float now)
        {
            if (now >= nextScan)
            {
                nextScan = now + 2f;
                present.Clear();
                foreach (var building in Planet.SettlementController.Buildings)
                {
                    if (!UpgradeEntry.Eligible(building, Planet) || !present.Add(building)) continue;
                    Include(building);
                }
                removed.Clear();
                foreach (var building in entries.Keys)
                    if (!present.Contains(building)) removed.Add(building);
                foreach (var building in removed) Remove(building);
                rescanCosts = false;
            }
            else
            {
                foreach (var building in pending)
                {
                    if (UpgradeEntry.Eligible(building, Planet) && Planet.SettlementController.Buildings.Contains(building))
                        Include(building);
                    else Remove(building);
                }
            }
            pending.Clear();
            if (!changed) return;
            Rows.Clear();
            Rows.AddRange(entries.Values);
            Rows.Sort(Compare);
            Revision++;
            changed = false;
        }

        void Include(BuildingActor building)
        {
            if (entries.TryGetValue(building, out var old))
            {
                if (!rescanCosts && old.Level == building.Level) return;
                Remove(building);
            }
            var entry = new UpgradeEntry(building);
            entries.Add(building, entry);
            AdjustTotals(entry, 1);
            changed = true;
        }

        static int Compare(UpgradeEntry a, UpgradeEntry b)
        {
            var byType = string.Compare(a.TypeName, b.TypeName, StringComparison.OrdinalIgnoreCase);
            if (byType != 0) return byType;
            var type = a.Building.GetBuildingType().CompareTo(b.Building.GetBuildingType());
            return type != 0 ? type : a.Building.Id.CompareTo(b.Building.Id);
        }

        void AdjustTotals(UpgradeEntry entry, int sign)
        {
            foreach (var cost in entry.Costs)
            {
                Totals.TryGetValue(cost.Key, out long value);
                value += sign * cost.Value;
                if (value == 0) Totals.Remove(cost.Key);
                else Totals[cost.Key] = value;
            }
        }

        internal void Remove(BuildingActor building)
        {
            if (!entries.TryGetValue(building, out var old)) return;
            AdjustTotals(old, -1);
            entries.Remove(building);
            changed = true;
        }

        internal bool Current(UpgradeEntry entry) =>
            entry != null && entries.TryGetValue(entry.Building, out var active) &&
            active.Level == entry.Level && entry.Building.Level == entry.Level &&
            UpgradeEntry.Eligible(entry.Building, Planet) &&
            Planet.SettlementController.Buildings.Contains(entry.Building);

        public void Dispose()
        {
            if (game)
            {
                game.OnBuildingPlaced -= BuildingChanged;
                game.OnBuildingFinished -= BuildingChanged;
                game.OnBuildingDestroyed -= BuildingChanged;
                game.OnBuildingUpgraded -= BuildingChanged;
            }
            if (research != null) research.OnResearchCompleted -= ResearchChanged;
        }
    }
}

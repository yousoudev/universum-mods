using System;
using System.Collections.Generic;
using BepInEx;
using Game.Actors.Planet;
using Game.Planet;
using Game.Services;
using Game.UI;
using UnityEngine;

namespace UniversumMods.BuildingUpgrades
{
    [BepInPlugin("io.github.yousoudev.buildingupgrades", "Building Upgrade Manager", "1.0.1")]
    public sealed class Plugin : BaseUnityPlugin
    {
        UpgradeIndex index;
        ManagerView view;
        MainHud hud;
        readonly Queue<UpgradeEntry> requests = new Queue<UpgradeEntry>();
        bool acceptedShortage, waiting;
        int queued, skipped;
        float nextBinding;
        string status = "";

        void Awake() => Logger.LogInfo($"Building Upgrade Manager {Info.Metadata.Version} loaded.");

        void Update()
        {
            try { Tick(); }
            catch (Exception error)
            {
                Logger.LogError(error);
                ResetSession();
                nextBinding = Time.unscaledTime + 5;
            }
        }

        static PlanetActor ActivePlanet() => PlanetInfo.Instance ? PlanetInfo.Instance.PlanetActor : null;

        void Tick()
        {
            var now = Time.unscaledTime;
            if (now < nextBinding) return;
            var ui = UIController.Instance;
            var planet = ActivePlanet();
            var currentHud = ui ? ui.mainHud : null;
            if (index != null && (planet != index.Planet || !hud || hud != currentHud)) ResetSession();
            if (index == null)
            {
                if (planet?.SettlementController?.Buildings == null || !GameInfo.Instance ||
                    !currentHud || !currentHud.discoveryText || !currentHud.workersAmountText ||
                    !currentHud.isActiveAndEnabled) { nextBinding = now + 0.25f; return; }
                hud = currentHud;
                index = new UpgradeIndex(planet, GameInfo.Instance);
                view = new ManagerView(hud, index, Begin, FlyTo, Confirm, Cancel);
            }
            index.Tick(now);
            bool interactive = hud.isActiveAndEnabled && ui.HUDEnabled && !ui.IsAlienPlanetUI &&
                !ui.FullScreenPanel && !(ui.mainMenuInstance && ui.mainMenuInstance.MenuParent.activeInHierarchy);
            view.SetAvailable(interactive);
            if (!interactive || !view.IsOpen) Cancel();
            if (requests.Count > 0 && !waiting) Dispatch();
            index.Tick(now);
            view.Refresh(now, status, waiting, requests.Count > 0);
        }

        void Begin(UpgradeEntry one)
        {
            if (requests.Count > 0 || index == null || index.Planet != ActivePlanet()) return;
            if (one != null) requests.Enqueue(one);
            else foreach (var entry in index.Rows) requests.Enqueue(entry);
            acceptedShortage = false;
            queued = skipped = 0;
            status = "";
        }

        void Dispatch()
        {
            for (int i = 0; i < 8 && requests.Count > 0; i++)
            {
                var entry = requests.Peek();
                var b = entry.Building;
                if (index.Current(entry))
                {
                    var settlement = index.Planet.SettlementController;
                    if (!acceptedShortage && (settlement.GetElectricityShortageOnDisable(b) < 0 ||
                        settlement.GetWaterShortageOnDisable(b) < 0))
                    {
                        waiting = true;
                        status = "Upgrading may interrupt water or electricity. Continue?";
                        return;
                    }
                    requests.Dequeue();
                    try
                    {
                        b.UpgradeBuilding();
                        if (b.UpgradeStorage != null || b.Level != entry.Level || !b.IsFinished || b.IsRemoved)
                        {
                            queued++;
                            index.Remove(b);
                            b.Planet.GameTipsController?.OnDoUpgradeButtonPressed?.Invoke(b);
                        }
                        else skipped++;
                    }
                    catch (Exception error)
                    {
                        Logger.LogWarning($"Upgrade request for building {b.Id}: {error}");
                        skipped++;
                    }
                }
                else { requests.Dequeue(); skipped++; }
            }
            status = requests.Count > 0 ? $"Requesting upgrades… {requests.Count} remaining" :
                skipped == 0 ? $"{queued} upgrade request{(queued == 1 ? "" : "s")} accepted." :
                $"{queued} accepted · {skipped} could not be requested.";
        }

        void FlyTo(UpgradeEntry entry)
        {
            if (index.Planet != ActivePlanet() || !index.Current(entry)) return;
            var target = entry.Building.Display?.Transform;
            if (target && CameraManager.CurrentCameraType == GameCameraType.ORBIT)
                index.Planet.FlyToController?.FlyTo(target, 3f, 0f);
        }

        void Confirm() { acceptedShortage = true; waiting = false; }

        void Cancel()
        {
            if (requests.Count > 0) status = $"{queued} accepted · remaining requests cancelled.";
            requests.Clear();
            waiting = acceptedShortage = false;
        }

        void ResetSession()
        {
            Cancel();
            view?.Dispose();
            view = null;
            index?.Dispose();
            index = null;
            hud = null;
            status = "";
        }

        void OnDestroy() => ResetSession();
    }
}

using Microsoft.Xna.Framework;
using Project1.Core.Entities.Actors;
using Project1.Core.Input;
using Project1.Core.Rendering;
using Project1.Core.Screens;
using Project1.Core.Simulation.Physics;
using Project1.Core.Systems.Entities;
using Project1.Core.Systems.Physics;
using Project1.Core.Towns.Zones;
using Project1.Core.UI.Hud;
using Project1.Framework;
using Project1.Framework.UI;
using System;
using System.Collections.Generic;

namespace Project1.Core.Systems.Zones;

[EnsureStaticCtorCall]
public static class ZoneSystem
{
    internal enum ZoneVisiblity { Individual, On, Off }
    sealed class ZonesGui : GroupBox
    {
        static ZoneDef[] ZoneDefs => field ??= [.. Def.Get<ZoneDef>()];// = [ZoneDefOf.Stockpile, ZoneDefOf.Growing];

        public ZonesGui()
        {
            var list = new ListBoxFinal<ZoneDef>(z => new ButtonFinal(() => z.LabelReadable, () => Zone.Edit(Ingame.MainViewportMap.Town, z), 96), 0)
                .AddItems(ZoneDefs);
            var combo = new ComboBoxFinalFinal<ZoneVisiblity>(Enum.GetValues<ZoneVisiblity>(), Visibility, 100, z => z.ToString());
            combo.SelectionChanged += (sender, e) => Visibility = e.SelectedItem;
            this.AddControlsHorizontally(list, combo);
        }
    }
    internal static ZoneVisiblity Visibility;
    static ZoneDef[] ZoneDefs => field ??= [.. Def.Get<ZoneDef>()];// = [ZoneDefOf.Stockpile, ZoneDefOf.Growing];

    public static void ToggleGui()
    {
        _guiNew.Value.Toggle();
    }
    //static readonly Lazy<Control> _guiNew = new(() => ContextMenuManager.CreateContextSubMenu("Zones", GetContextSubmenuItems()));
    static readonly Lazy<Control> _guiNew = new(() => new ZonesGui().ToWindow("Zones"));
    static IEnumerable<(string, Action)> GetContextSubmenuItems()
    {
        foreach (var def in ZoneDefs)
            yield return (def.LabelReadable, () => Zone.Edit(Ingame.MainViewportMap.Town, def));
    }
    static ZoneSystem()
    {
        /*Hotkey = */HotkeySettings.RegisterHotkey(ToolManagement.HotkeyCategoryManagement, "Zones", ()=> _guiNew.Value.Toggle(), System.Windows.Forms.Keys.Y);
        //ZoneDefs = [.. Def.Get<ZoneDef>()];

        Registry.Register<EntitySpawnedNewEvent>(OnEntitySpawned);
        Registry.Register<EntityDespawnedNewEvent>(OnEntityDepawned);
        Registry.Register<EntityPhysicsEnabledChangedEvent>(OnEntityPhysicsEnabledChanged);
        Registry.Register<ZoneCreatedEvent>(OnZoneCreated);
        Registry.Register<ZoneDeletedEvent>(OnZoneDeleted);
        Registry.Register<ZoneCellsChangedEvent>(OnZoneCellsChanged);
    }

    private static void OnZoneCellsChanged(ZoneCellsChangedEvent e)
    {
        foreach(var (zone, cell) in e.Removed)
        {
            var above = cell.Above;
            foreach(var entity in zone.Map.GetEntitiesAt(above))
            {
                if (!entity.AtRest)
                    continue;

                zone.Map.World.Events.Post(new EntityExitedZoneEvent(entity, zone));
            }
        }
    }

    private static void OnZoneDeleted(ZoneDeletedEvent e)
    {
        foreach (var cell in e.Zone.Cells)
        {
            foreach (var entity in e.Zone.Map.GetEntitiesAt(cell.Above))
            {
                if (!entity.AtRest)
                    continue;

                e.Zone.Map.World.Events.Post(new EntityExitedZoneEvent(entity, e.Zone));
            }
        }
    }

    private static void OnZoneCreated(ZoneCreatedEvent e)
    {
        foreach (var cell in e.Zone.Cells)
        {
            foreach (var entity in e.Zone.Map.GetEntitiesAt(cell.Above))
            {
                if (!entity.AtRest)
                    continue;

                e.Zone.Map.World.Events.Post(new EntityEnteredZoneEvent(entity, e.Zone));
            }
        }
    }
    private static void OnEntityPhysicsEnabledChanged(EntityPhysicsEnabledChangedEvent e)
    {
        var entity = e.Entity;
        var manager = entity.Map.Town.ZoneManager;
        var cell = entity.Cell.Below;
        var world = entity.World;
        if (manager.GetZoneAt(cell) is Zone zone)
        {
            if (entity.AtRest)
                world.Events.Post(new EntityEnteredZoneEvent(entity, zone));
            else
                world.Events.Post(new EntityExitedZoneEvent(entity, zone));
        }
    }
    private static void OnEntitySpawned(EntitySpawnedNewEvent e)
    {
        var entity = e.Entity;
        if (!entity.AtRest)
            return;
        var manager = entity.Map.Town.ZoneManager;
        if (manager.GetZoneAt(e.Entity.Cell.Below) is Zone zone)
            entity.World.Events.Post(new EntityEnteredZoneEvent(entity, zone));
    }
    private static void OnEntityDepawned(EntityDespawnedNewEvent e)
    {
        var entity = e.Entity;
        var supportCell = entity.Cell.Below;
        var manager = entity.Map!.Town.ZoneManager;
        if (manager.GetZoneAt(supportCell) is not Zone zone)
            return;
        entity.World.Events.Post(new EntityExitedZoneEvent(entity, zone));
    }
    //internal static void Draw(Zone zone, RenderContext ctx)
    //{
    //    if (Visibility == ZoneVisiblity.Off)
    //        return;

    //    if (Visibility == ZoneVisiblity.Individual && zone.Hide)
    //        return;

    //    var opacity = SelectionManager.IsSelected(zone)
    //        ? UIManager.FlashingValue
    //        : 1f;

    //    zone.Cells.DrawBlocks(ctx, opacity);
    //}
    internal static void Draw(Zone zone, RenderContext ctx)
    {
        if (Visibility == ZoneVisiblity.Off)
            return;
        if (Visibility == ZoneVisiblity.Individual && zone.Hide)
            return;

        var tint = zone.Cells.Color;

        if (SelectionManager.IsSelected(zone))
        {
            var alpha = (byte)(tint.A * UIManager.FlashingValue);
            tint = new Color(tint.R, tint.G, tint.B, alpha);
        }

        zone.Cells.DrawBlocks(ctx, tint);
    }

    extension(Actor actor)
    {
        public bool CanReach(Zone zone) => actor.CanReach(zone[0]);
    }
}

using Microsoft.Xna.Framework.Graphics;
using Project1.Core.Events;
using Project1.Core.Graphics;
using Project1.Core.Interactions;
using Project1.Core.Rendering;
using Project1.Core.Screens;
using Project1.Core.Simulation;
using Project1.Core.Systems.Inventory;
using Project1.Core.Systems.Materials;
using Project1.Core.UI.Hud;
using Project1.Core.UI.NamePlates;
using Project1.Framework;
using Project1.Framework.Helpers;
using Project1.Framework.Serialization;
using Project1.Framework.UI;
using System;
using System.Collections.Generic;

namespace Project1.Core.Entities;

public abstract class EntityComp<TConfig> : EntityComp
where TConfig : EntityComp.Spec
{
    public new TConfig Defaults => (TConfig)base.Defaults;
}
public abstract class EntityComp : EventOwner
{
    public Entity Owner;
    public int RuntimeIndex;

    public EntityComp() { }

    public abstract EntityCompDef CompDef { get; }
    internal Spec Defaults { get; private set; }
    public override string LabelReadable => this.CompDef.LabelReadable;
    protected override MapBase Map => this.Owner.Map;
    public abstract string Name { get; }
    protected override StaticWorld World => field ??= (StaticWorld)this.Owner.World;

    public virtual void Draw(MySpriteBatch sb, DrawObjectArgs e) { }
    public virtual void DrawAfter(MySpriteBatch sb, RenderContext ctx) { }
    public virtual void DrawMouseover(MySpriteBatch sb, RenderContext ctx) { }
    public virtual void DrawUI(SpriteBatch sb, MapView viewport) { }
    public virtual IEnumerable<Entity> GetChildren() { yield break; }
    public virtual void GetChildren(List<GameObjectSlot> list) { }
    public virtual void GetClientActions(GameObject parent, List<ContextAction> actions) { }
    public virtual void GetContainers(List<Container> list) { }
    public virtual GroupBox GetGUI() { return null; }
    public virtual void GetInteractions(GameObject parent, List<Interaction> actions) { }
    public virtual Control GetParametrizer() => null;
    public virtual void Initialize(GameObject parent) { }
    public virtual void OnHealthBarCreated(GameObject parent, Nameplate plate) { }
    public virtual void OnNameplateCreated(GameObject parent, Nameplate plate) { }
    public virtual void OnObjectLoaded(GameObject parent) { }
    public virtual void OnObjectSynced(GameObject parent) { }
    public virtual void OnSpawn(MapBase newMap) { }
    public virtual void OnTooltipCreated(Control tooltip) { }
    public virtual void Randomize(GameObject parent, RandomThreaded random) { this.Initialize(parent); }
    public virtual void Read(IDataReader r) { }
    public virtual void SetMaterial(MaterialDef mat) { }
    public virtual void Tick() { }
    public virtual void TickOffMap() { }
    public override string ToString() => this.LabelReadable;
    public virtual void Write(IDataWriter w) { }

    internal virtual void ApplyQuality(Entity parent, QualityDef quality) { }
    internal virtual void CopyFrom(EntityComp source) { }
    internal virtual ContextAction GetContextActivate(GameObject parent, GameObject player) => null;
    internal virtual ContextAction GetContextRB(GameObject parent, GameObject player) => null;
    internal virtual GroupBox GetDetailedGui() => null;
    internal virtual void GetEquippedActionsWithTarget(GameObject parent, GameObject actor, InteractionTarget t, List<Interaction> list) { }
    internal virtual IEnumerable<Control> GetInspectorControls() { yield break; }
    internal virtual void GetInterface(GameObject parent, Control box) { }
    [Obsolete]
    internal virtual void GetManagementInterface(GameObject gameObject, Control box) { }
    internal virtual void GetQuickButtons(SelectionManager info, GameObject parent) { }
    internal virtual IEnumerable<GameObjectSlot> GetSlots() { yield break; }
    internal virtual IEnumerable<ButtonFinal> GetTabs() { yield break; }
    internal virtual IEnumerable<Control> GetTooltipControls() { yield break; }
    internal virtual void InitializeOnce() { }
    internal virtual void Load(GameObject parent, SaveTag tag) => this.LoadExtra(tag);
    internal virtual void LoadExtra(SaveTag tag) { }
    internal virtual void OnAllEntityRefsLoaded() { }
    internal virtual void OnKill() { }
    internal virtual void OnMapLoaded(GameObject parent) { }
    internal virtual void PostLoad() { }
    internal virtual void PostMapLoad() { }
    internal virtual void PostResolve() { }
    internal virtual void PreLoad() { }
    internal virtual void Resolve() { }
    internal virtual List<SaveTag> Save() => null;
    internal SaveTag SaveAs(string name = "")
    {
        var tag = new SaveTag(SaveTag.Types.Compound, name);
        this.SaveExtra(tag);
        return tag.Value != null ? tag : null;
    }
    internal virtual void SaveExtra(SaveTag tag)
    {
        var list = this.Save();
        if (list != null)
            foreach (var t in list)
                tag.Add(t);
    }
    internal virtual void SyncRead(GameObject parent, IDataReader r) { }
    internal virtual void SyncWrite(IDataWriter w) { }
    internal virtual void Validate() { }

    public abstract class Spec
    {
        public abstract Type CompClass { get; }

        internal abstract void ApplyDefaults(EntityComp props);
        internal abstract EntityComp CreateComp();
    }
    public abstract class Spec<T> : Spec where T : EntityComp, new()
    {
        public override Type CompClass => typeof(T);

        protected virtual void ApplyDefaultsTo(T comp) { }

        internal sealed override void ApplyDefaults(EntityComp comp)
        {
            comp.Defaults = this;
            this.ApplyDefaultsTo((T)comp);
        }
        internal sealed override T CreateComp() => new();
    }
}
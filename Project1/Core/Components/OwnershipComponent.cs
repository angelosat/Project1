using Project1.Core.Entities;
using Project1.Core.Entities.Actors;
using Project1.Core.Networking;
using Project1.Core.Networking.Inventory;
using Project1.Framework;
using Project1.Framework.Helpers;
using Project1.Framework.Serialization;
using Project1.Framework.UI;
using System;
using System.Collections.Generic;
using System.Linq;

namespace Project1.Core.Components
{
    public sealed class OwnershipComponent : EntityComp
    {
        static Control ActorList;

        readonly ButtonFinal BtnOwner = new("Owner");
        public Actor ItemOwner;

        public OwnershipComponent()
        {

        }
        OwnershipComponent(int owner)
        {
            this.OwnerRef = owner;
        }

        public override EntityCompDef CompDef => EntityCompDefOf.Ownership;
        public override string Name { get; } = "Ownership";
        public EntityRefId OwnerRef { get; private set; } = -1;

        public new OwnershipComponent Initialize(GameObject owner = null)
        {
            this.OwnerRef = owner == null ? -1 : owner.RefId;
            return this;
        }
        public override void OnTooltipCreated(Control tooltip)
        {
            if (this.Owner.Net == null)
                return;
            tooltip.AddControlsBottomLeft(Label.ParseWrap("Owner: ", this.ItemOwner));
        }
        static public bool Owns(GameObject owner, GameObject obj)
        {
            if (!obj.TryGetComponent("Ownership", out OwnershipComponent ownership))
                throw new Exception();
            return ownership.OwnerRef == owner.RefId;
        }
        public override void Read(IDataReader r)
        {
            this.OwnerRef = r.ReadInt32();
        }
        public void SetOwner(GameObject parent, int actorID)
        {
            this.OwnerRef = actorID;
        }
        public override void Write(IDataWriter w)
        {
            w.Write(this.OwnerRef);
        }

        internal override void GetManagementInterface(GameObject gameObject, Control box)
        {
            var setOwnerBtn = new ButtonFinal("Set Owner")
            {
                LeftClickAction = () =>
                {
                    //150, 400
                    var listNpc = new ListBoxNoScroll<GameObject, Label>(o => new Label(o?.Name ?? "None", () => PacketPlayerSetItemOwner.Send(Client.Instance, gameObject.RefId, -1)));
                    listNpc.AddItems(gameObject.Map.Town.GetMembers().Prepend(null));
                    listNpc.Toggle();
                }
            };
            var alllist = new List<GameObject>() { null };
            alllist.AddRange(gameObject.Map.Town.GetMembers());

            var comp = gameObject.GetComponent<OwnershipComponent>();
            var setownercombo = new ComboBoxNewNew<GameObject>(150, "Owner",
                A => A?.Name ?? "None",
                o => PacketPlayerSetItemOwner.Send(Client.Instance, gameObject.RefId, o != null ? o.RefId : -1),
                () => comp.OwnerRef == -1 ? null : gameObject.World.Resolve(comp.OwnerRef),
                () => alllist.Prepend(null));

            box.AddControls(setownercombo);
        }
        internal override IEnumerable<ButtonFinal> GetTabs()
        {
            ActorList ??= new ListBoxNoScroll<Actor, ButtonFinal>(a => new ButtonFinal(a?.Name ?? "none", () => PacketPlayerSetItemOwner.Send(Client.Instance, this.Owner.RefId, a?.RefId ?? -1)))
                                                                   .AddItems(this.Owner.Map.Town.GetMembers().Prepend(null))
                                                                   .ToPanelLabeled("Select owner")
                                                                   .HideOnRightClick()
                                                                   .HideOnLeftClick()
                                                                   ;


            yield return BtnOwner.SetLeftClickAction(() => ActorList.SetLocation(UIManager.Mouse).Toggle()) as ButtonFinal;
        }
        internal override void LoadExtra(SaveTag tag)
        {
            tag.TryGetTagValue<int>("Owner", v => this.OwnerRef = v);
        }
        internal override void SaveExtra(SaveTag tag)
        {
            tag.Save("Owner", this.OwnerRef);
        }

        public new class Spec : Spec<OwnershipComponent> { }
    }
}

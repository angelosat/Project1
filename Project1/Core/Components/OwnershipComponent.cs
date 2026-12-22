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
        public override EntityCompDef CompDef => EntityCompDefOf.Ownership;
        public new class Spec : Spec<OwnershipComponent> { }
        public override string Name { get; } = "Ownership";
        public EntityRefId OwnerRef { get; private set; } = -1;
        public Actor ItemOwner;

        public new OwnershipComponent Initialize(GameObject owner = null)
        {
            this.OwnerRef = owner == null ? -1 : owner.RefId;
            return this;
        }
        public OwnershipComponent()
        {

        }
        OwnershipComponent(int owner)
        {
            this.OwnerRef = owner;
        }
        public override void Write(IDataWriter w)
        {
            w.Write(this.OwnerRef);
        }
        public override void Read(IDataReader r)
        {
            this.OwnerRef = r.ReadInt32();
        }
        internal override void SaveExtra(SaveTag tag)
        {
            //tag.Add(this.OwnerRef.Save("Owner"));
            tag.Save("Owner", this.OwnerRef);
        }
        internal override void LoadExtra(SaveTag tag)
        {
            tag.TryGetTagValue<int>("Owner", v => this.OwnerRef = v);
        }

        public override void OnTooltipCreated(Control tooltip)
        {
            if (this.Owner.Net == null)
                return;
            var owner = this.Owner.World.Resolve(this.OwnerRef);
            tooltip.AddControlsBottomLeft(Label.ParseWrap("Owner: ", this.ItemOwner));
        }

        static public bool Owns(GameObject owner, GameObject obj)
        {
            if (!obj.TryGetComponent("Ownership", out OwnershipComponent ownership))
                throw new Exception();
            return ownership.OwnerRef == owner.RefId;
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

            //setownercombo.OnGameEventAction = a =>
            //{
            //    switch ((Message.Types)a.Type)
            //    {
            //        case Message.Types.NpcsUpdated:
            //            alllist.Clear();
            //            alllist.Add(null);
            //            alllist.AddRange(gameObject.Map.Town.GetMembers());
            //            break;
            //        default:
            //            break;
            //    }
            //};
            box.AddControls(setownercombo);
        }

        public void SetOwner(GameObject parent, int actorID)
        {
            this.OwnerRef = actorID;
            //parent.Net.EventOccured((int)Message.Types.ItemOwnerChanged, parent.RefId);
        }
        static Control ActorList;
        //internal override void GetSelectionInfo(IUISelection info, GameObject parent)
        //{
        //    info.AddInfo(new Label() { TextFunc = () => string.Format("Assigned to {0}", parent.Town.GetMembers().FirstOrDefault(a => a.GetPossesions().Contains(parent))?.Name ?? "none") });
        //}
        readonly ButtonFinal BtnOwner = new("Owner");
        internal override IEnumerable<ButtonFinal> GetTabs()
        {
            //var parent = this.ItemOwner;
            //dimensions 200, 200, 
            if (ActorList is null)
                ActorList = new ListBoxNoScroll<Actor, ButtonFinal>(a => new ButtonFinal(a?.Name ?? "none", () => PacketPlayerSetItemOwner.Send(Client.Instance, this.Owner.RefId, a?.RefId ?? -1)))
                                                                   .AddItems(this.Owner.Map.Town.GetMembers().Prepend(null))
                                                                   .ToPanelLabeled("Select owner")
                                                                   .HideOnRightClick()
                                                                   .HideOnLeftClick()
                                                                   ;


            yield return BtnOwner.SetLeftClickAction(() => ActorList.SetLocation(UIManager.Mouse).Toggle()) as ButtonFinal;
            //yield return ("Owner", () => ActorList.SetLocation(UIManager.Mouse).Toggle());
        }
    }
}

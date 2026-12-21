using Microsoft.Xna.Framework;
using Project1.Core.Entities;
using Project1.Core.Towns.Stockpiles;
using Project1.Core.Blocks;
using Project1.Core.Entities.Actors;
using Project1.Core.Helpers;
using Project1.Core.Legacy.Storage;
using Project1.Core.Simulation;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using Project1.Framework.Serialization;
using Project1.Framework;
using Project1.Core.Loot;
using System.Linq;

namespace Project1.Core
{
    partial class BlockStorage : Block
    {
        public class BlockStorageEntity : BlockEntity, IStorage
        {
            Vector3 Global;
            readonly int Capacity = 4;
            readonly StorageSettings Settings = new();
            public ObservableCollection<GameObject> Contents = new();
            public int ID { get; }
            StorageSettings IStorage.Settings => this.Settings;
            public bool IsFull => this.Contents.Count == this.Capacity;

            MapBase IStorage.Map => this.Map;
            public BlockStorageEntity(BlockDef def, IntVec3 originGlobal)
                : base(def, originGlobal)
            { 
            }
            public bool Accepts(Entity item)
            {
                throw new NotImplementedException();
            }
            public Dictionary<InteractionTarget, int> GetPotentialHaulTargets(Actor actor, GameObject item, out int maxamount)
            {
                var dic = new Dictionary<InteractionTarget, int>();
                maxamount = item.StackMax;
                if (this.Contents.Count < 4)
                {
                    dic.Add(new InteractionTarget(actor.Map, this.Global), maxamount);
                }

                return dic;
            }

            public bool IsValidStorage(Entity item, InteractionTarget target, int quantity)
            {
                if (this.Contents.Count == this.Capacity)
                {
                    return false;
                }

                return this.Accepts(item);
            }
            public void Insert(GameObject obj)
            {
                if (this.IsFull)
                {
                    throw new Exception();
                }

                this.Contents.Add(obj);
                obj.Global = this.Global;
            }
            internal void Remove(GameObject item)
            {
                this.Contents.Remove(item);
            }
            public override void OnSpawned(MapBase map, IntVec3 global)
            {
                base.OnSpawned(map, global);
                this.Global = global;
            }
            public override void OnRemoved(MapBase map, IntVec3 global)
            {
                foreach (var i in this.Contents)
                {
                    //map.Net.PopLoot(i, global, Vector3.Zero);
                    LootSystem.PopLoot(this.Contents.Cast<Entity>(), map, global, Vector3.Zero);
                }
            }

            protected override void AddSaveData(SaveTag save)
            {
                save.Add(this.Global.Save("Global"));
                var contents = new SaveTag(SaveTag.Types.List, "Contents", SaveTag.Types.Compound);
                foreach (var obj in this.Contents)
                {
                    contents.Add(new SaveTag(SaveTag.Types.Compound, "", obj.Save()));
                }

                save.Add(contents);
            }

            protected override void LoadExtra(SaveTag tag)
            {
                this.Global = tag["Global"].LoadVector3();
                var contents = tag["Contents"].Value as List<SaveTag>;
                foreach (var i in contents)
                {
                    var obj = GameObject.Load(i);
                    this.Contents.Add(obj);
                    obj.Global = this.Global;
                }
            }

            protected override void WriteExtra(IDataWriter w)
            {
                w.Write(this.Global);
                w.Write(this.Contents.Count);
                foreach (var i in this.Contents)
                {
                    i.Write(w);
                }
            }
            protected override void ReadExtra(IDataReader r)
            {
                this.Global = r.ReadVector3();
                var count = r.ReadInt32();
                for (int i = 0; i < count; i++)
                {
                    var obj = GameObject.Create(r);
                    this.Contents.Add(obj);
                }
            }

            public InteractionTarget GetBestHaulTarget(GameObject actor, GameObject item)
            {
                throw new NotImplementedException();
            }

            public IEnumerable<InteractionTarget> GetPotentialHaulTargets(GameObject actor, GameObject item)
            {
                throw new NotImplementedException();
            }

            public IEnumerable<InteractionTarget> GetPotentialHaulTargets(Actor actor, GameObject item)
            {
                throw new NotImplementedException();
            }
        }
    }
}
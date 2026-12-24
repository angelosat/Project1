using Project1.Core.Entities.Actors;
using Project1.Core.Helpers;
using Project1.Framework;
using Project1.Framework.Serialization;
using Project1.Framework.UI;
using System.Collections.Generic;

namespace Project1.Core.Entities;

public class DefComponent : EntityComp
{
    public EntityRefId AuthorId = EntityRefId.Null;
    public string CustomName = "";
    public bool InCatalogue = true;

    public Actor Author
    {
        get => this.Owner.World.Resolve<Actor>(this.AuthorId);
        set => this.AuthorId = value.RefId;
    }
    public override EntityCompDef CompDef => EntityCompDefOf.DefComp;
    public override string Name { get; } = "Info";
    public string ParentName
    {
        get => string.IsNullOrEmpty(this.CustomName) ? this.Owner.Def.LabelReadable : this.CustomName;
        set => this.CustomName = value;
    }

    public override void Read(IDataReader r)
    {
        this.CustomName = r.ReadString();
        this.AuthorId = r.ReadEntityRefId();
    }
    public override void Write(IDataWriter w)
    {
        w.Write(this.CustomName);
        w.Write(this.AuthorId);
    }

    internal override void CopyFrom(EntityComp source)
    {
        var comp = (DefComponent)source;
        this.CustomName = comp.CustomName;
    }
    internal override IEnumerable<Control> GetInspectorControls()
    {
        if (this.Author is null)
            yield break;

        yield return new LabelNew($"Author: {this.Author.Name}");

    }
    internal override void LoadExtra(SaveTag tag)
    {
        this.CustomName = tag.LoadString("CustomName");
        if (tag.TryLoadInt("Author", out var authorId)) this.AuthorId = authorId;
    }
    internal override void SaveExtra(SaveTag tag)
    {
        tag.Save("CustomName", this.CustomName);
        ((int)this.AuthorId).Save(tag, "Author");
    }
}

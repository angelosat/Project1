using Microsoft.Xna.Framework;
using Project1.Core.Animations;
using Project1.Core.Entities.Actors;
using Project1.Core.Entities.Stats;
using Project1.Framework.UI;

namespace Project1.Core.Systems.Stats;

sealed class StatContribution(Actor owner, StatDef def, BoneDef source)
{
    float? _value;
    internal ContributionType CType;
    internal readonly StatDef Def = def;
    internal Actor Owner = owner;
    internal readonly BoneDef Source = source;

    internal string Label => $"{this.Def.LabelReadable}: {this.Value.ToString(this.Def.StringFormat)}";
    internal float Value => this._value ??= this.Def.CalculateFor(this.Owner);

    internal Control CreateGui() =>
        new Label($"{this.Label} ({this.Source.LabelReadable})") { TextColorFunc = () => this.Value > 0 ? Color.Lime : Color.Red };//: {this.Owner.Body.FindBone(this.Source).Material.Label} x{this.Owner.Quality.Multiplier:0.00} from {this.Owner.Quality.Label} Quality)") { TextColorFunc = () => this.Value > 0 ? Color.Lime : Color.Red };
    internal void SetValue(float value) => this._value = value;

    internal enum ContributionType { Additive, Multiplicative }
}
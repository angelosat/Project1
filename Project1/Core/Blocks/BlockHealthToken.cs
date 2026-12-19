using Project1.Core.Simulation;
using System;

namespace Project1.Core.Blocks;

public interface IBlockHealth
{
    float HealthPercentage { get; }
}

internal class BlockHealthToken : IBlockHealth
{
    readonly static int TimerMax = Ticks.FromHours(1);
    int Timer = TimerMax;
    internal int Lifetime => TimerMax - this.Timer;
    public float HealthPercentage => (float)this.CurrentHp / this.TotalHp;
    void Refresh() => this.Timer = TimerMax;
    internal void Tick() => this.Timer--;
    internal bool HasExpired => this.Timer <= 0;
    //readonly internal Cell Cell;
    readonly internal Chunk Chunk;
    readonly internal int CellIndex;
    private readonly int TotalHp;
    private int CurrentHp;

    internal BlockHealthToken(Chunk chunk, int cellIndex)
    {
        var material = chunk.GetMaterial(cellIndex);
        var hitpoints = chunk.GetHitPoints(CellIndex);
        this.TotalHp = Cell.HitPointsMax * material.BreakResistance;
        this.CurrentHp = hitpoints * material.BreakResistance;
        //this.Cell = cell;
        this.Chunk = chunk;
        this.CellIndex = cellIndex;
    }

    internal BlockDamageResult ApplyWork(int work)
    {
        this.Refresh();
        this.CurrentHp = Math.Min(this.TotalHp, Math.Max(0, this.CurrentHp + work));
        if (this.CurrentHp == 0)
        {
            //this.Cell.HitPoints = 0;
            this.Chunk.SetHitPoints(this.CellIndex, 0);
            return BlockDamageResult.HitPointsDepleted;
        }
        //var nextDamageStage = (this.TotalHp - this.CurrentHp) / this.Cell.Material.BreakResistance;
        var nextDamageStage = (this.TotalHp - this.CurrentHp) / this.Chunk.GetMaterial(this.CellIndex).BreakResistance;
        var dmg = this.Chunk.GetDamage(this.CellIndex);
        var currentDamageStage = dmg;
        if (nextDamageStage != currentDamageStage)
        {
            //this.Cell.Damage = nextDamageStage;
            this.Chunk.SetDamage(this.CellIndex, nextDamageStage);
            return BlockDamageResult.DamageLevelChanged;
        }
        return BlockDamageResult.NoChange;
    }

    internal enum BlockDamageResult { NoChange, DamageLevelChanged, HitPointsDepleted }
}

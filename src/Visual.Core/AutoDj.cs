namespace Visual.Core;

/// <summary>Project setting: scene changes that follow the music.</summary>
public sealed class AutoDj
{
    public bool Enabled { get; set; } = true;
    public int Bars { get; set; } = 16;      // a change every this many bars (the least, with RandomBars)
    public bool RandomBars { get; set; }     // each scene lasts a random number of bars between Bars and BarsMax
    public int BarsMax { get; set; } = 32;
    public bool Drops { get; set; } = true;  // cut at once on a drop; change on the next "1" when the intensity (energy) jumps
    /// <summary>0..1, how big an energy change has to be to count as a drop or jump: 1 = very touchy, 0.5 = default.</summary>
    public float Sensitivity { get; set; } = 0.5f;
    /// <summary>Rotate through every scene in the flow (in order, or shuffled by the project's setting) instead of
    /// picking one whose intensity matches the energy.</summary>
    public bool IgnoreLevel { get; set; }
}

/// <summary>
/// Runtime of the Auto DJ. While the music has a clear beat it changes scene on the "1" of the bar every Bars bars,
/// to one whose intensity (Scene.Level) matches the energy; a drop cuts at once to a strong one.
/// Without a beat (silence, no music) it does nothing and the scenes' durations work as usual.
/// </summary>
public sealed class AutoDjRunner(Random? rng = null)
{
    // ponytail: calibration knobs (energy points 0..100, seconds); tuned with synthetic music, retune with real sets
    const float SoftBelow = 35, StrongFrom = 70, JumpBy = 35, TrustSeconds = 20;
    const int DropMinBars = 2, JumpMinBars = 4;

    readonly Random rng = rng ?? new();
    int scene = -1, last = -1, jump, target; // target: bars this scene lasts (0 = pick) // jump: -1 energy fell, +1 rose (change on the next "1")
    double prevPhase;
    float sinceSure = float.MaxValue, sceneEnergy;
    readonly DropWatch drop = new();

    // for the remote's graph: GraphLength slots of 0.5 s (90 s), oldest first
    public const int GraphLength = 180, GEnergy = 0, GPunch = 1, GUp = 2, GDown = 3, GDrop = 4, GCut = 5;
    public const int CutBars = 1, CutJump = 2, CutDrop = 3, CutOther = 4;
    const double GraphSlot = 0.5;
    double slot;
    float punchMax;
    int mark;
    /// <summary>Series G*: the energy, its fast version (the slot's highest), the levels that would cut now
    /// (up, down, drop; -1 = it can't) and which kind of change happened in the slot (Cut*, 0 = none).</summary>
    public int[][] Graph { get; } = Enumerable.Range(0, GCut + 1)
        .Select(i => Enumerable.Repeat(i is GUp or GDown or GDrop ? -1 : 0, GraphLength).ToArray()).ToArray();

    /// <summary>Driving the changes now (enabled, music with a clear beat, two scenes or more).</summary>
    public bool Active { get; private set; }
    /// <summary>Whole bars played in the current scene.</summary>
    public int Bar { get; private set; }
    /// <summary>Why it changes on the next "1" before the bar count is up; "" = no reason.</summary>
    public string Pending { get; private set; } = "";
    public string LastChange { get; private set; } = "";

    /// <summary>Bars the current scene lasts before the change.</summary>
    public int Target(AutoDj c) => target > 0 ? target : c.Bars;

    int PickTarget(AutoDj c) => c.RandomBars ? rng.Next(c.Bars, Math.Max(c.Bars, c.BarsMax) + 1) : c.Bars;

    public string Status(AutoDj c, Project p) =>
        !c.Enabled ? "Apagado"
        : p.Scenes.Count(s => !s.Skip) < 2 ? "Hace falta más de una escena en el flujo"
        : !Active ? "Esperando música con ritmo claro; mientras, cada escena usa su duración"
        : $"Compás {Bar + 1}/{Target(c)}" + (Pending != "" ? $" · cambia en el próximo 1 ({Pending})" : "");

    public void Update(AutoDj c, Player pl, MusicMeter m, float dt)
    {
        var sc = pl.Project.Scenes;
        float k = 1.5f - Math.Clamp(c.Sensitivity, 0, 1); // thresholds scale: 0.5 (touchy) .. 1.5 (calm)
        if (pl.Current != scene) // changed by hand, by duration or by the auto strobe
        {
            if (scene >= 0) mark = CutOther;
            Reset(pl, m.Energy);
        }
        if (target == 0 || (!c.RandomBars && target != c.Bars) || target < c.Bars || target > Math.Max(c.Bars, c.BarsMax)) target = PickTarget(c);
        sinceSure = m.Locked || m.Confidence >= 0.5f ? 0 : sinceSure + dt;
        Active = c.Enabled && m.Bpm > 0 && !m.Silence && sinceSure < TrustSeconds && sc.Count(s => !s.Skip) > 1;
        pl.AutoDriving = Active;
        double ph = m.BarPhase;
        bool downbeat = ph < prevPhase - 2; // 3.9 -> 0.1
        prevPhase = ph;

        drop.Update(m, dt, Active, k); // only measured while active: music starting after silence isn't a drop
        Record(c, m, dt, k);
        if (!Active) return;

        if (c.Drops && drop.Ready && Bar >= DropMinBars)
        {
            m.MarkDownbeat(drop.Take()); // the drop started when the jump did, on a "1"
            prevPhase = m.BarPhase;
            mark = CutDrop;
            Change(c, pl, 3, "drop", m.Punch);
            return;
        }
        if (c.Drops && jump == 0 && Bar >= JumpMinBars)
            jump = m.Energy < sceneEnergy - JumpBy * k ? -1 : m.Energy > sceneEnergy + JumpBy * k ? 1 : 0;
        Pending = jump < 0 ? "bajó la energía" : jump > 0 ? "subió la energía" : "";
        if (!downbeat) return;
        Bar++;
        if (jump == 0 && Bar < target) return;
        // the slow energy is still on its way after a jump: the fast one says where it goes
        float e = jump < 0 ? MathF.Min(m.Energy, m.Punch) : jump > 0 ? MathF.Max(m.Energy, m.Punch) : m.Energy;
        mark = jump != 0 ? CutJump : CutBars;
        Change(c, pl, e < SoftBelow ? 1 : e < StrongFrom ? 2 : 3, Pending != "" ? Pending : $"{Bar} compases", e);
    }

    void Record(AutoDj c, MusicMeter m, float dt, float k)
    {
        punchMax = Math.Max(punchMax, m.Punch);
        if ((slot += dt) < GraphSlot) return;
        slot %= GraphSlot;
        bool jumps = Active && c.Drops && jump == 0 && Bar >= JumpMinBars;
        static int Line(bool on, float v) => on && v is >= 0 and <= 100 ? (int)MathF.Round(v) : -1;
        int[] now = [(int)MathF.Round(m.Energy), (int)MathF.Round(punchMax), Line(jumps, sceneEnergy + JumpBy * k),
            Line(jumps, sceneEnergy - JumpBy * k), Line(Active && c.Drops && Bar >= DropMinBars, drop.Line), mark];
        for (int i = 0; i < now.Length; i++)
        {
            Array.Copy(Graph[i], 1, Graph[i], 0, GraphLength - 1);
            Graph[i][^1] = now[i];
        }
        punchMax = 0;
        mark = 0;
    }

    /// <summary>To a scene of the level (the nearest one there is), at random, not the current or the one before;
    /// with IgnoreLevel, simply the next one.</summary>
    void Change(AutoDj c, Player pl, int level, string why, float energy)
    {
        var sc = pl.Project.Scenes;
        var others = Enumerable.Range(0, sc.Count).Where(i => i != pl.Current && !sc[i].Skip).ToList();
        if (others.Count == 0) return;
        if (c.IgnoreLevel)
        {
            pl.Next();
            LastChange = $"{why} → {sc[pl.Current].Title}";
            Reset(pl, energy);
            return;
        }
        int gap = others.Min(i => Math.Abs(sc[i].Level - level));
        var pick = others.Where(i => Math.Abs(sc[i].Level - level) == gap).ToList();
        if (pick.Count > 1) pick.Remove(last);
        pl.GoTo(pick[rng.Next(pick.Count)]);
        LastChange = $"{why} → {Scene.LevelNames[sc[pl.Current].Level].ToLowerInvariant()}: {sc[pl.Current].Title}";
        Reset(pl, energy);
    }

    void Reset(Player pl, float energy)
    {
        last = scene;
        scene = pl.Current;
        Bar = 0;
        target = 0;
        jump = 0;
        Pending = "";
        sceneEnergy = energy;
    }
}

/// <summary>A drop: the fast energy jumps well above the recent low (a break or build-up) and stays there a moment.</summary>
public sealed class DropWatch
{
    // ponytail: calibration knobs (energy points 0..100, seconds); tuned with synthetic music
    const float Rise = 45, Hold = 0.15f, LowRise = 5, StrongFrom = 70;
    float low = 100, held;
    bool armed;

    /// <summary>A drop is happening and wasn't taken yet.</summary>
    public bool Ready => armed && held >= Hold;

    /// <summary>The fast energy a drop has to pass now.</summary>
    public float Line { get; private set; }

    /// <param name="on">measuring; off forgets the recent low</param>
    /// <param name="k">thresholds scale: 0.5 touchy .. 1.5 calm</param>
    public void Update(MusicMeter m, float dt, bool on, float k)
    {
        low = on ? MathF.Min(m.Energy, low + LowRise * dt) : 100;
        Line = MathF.Max(low + Rise * k, StrongFrom);
        if (m.Punch - low < Rise * k / 2) armed = true; // back near the low: the next jump is a new drop
        held = m.Punch - low > Rise * k && m.Punch >= StrongFrom ? held + dt : 0;
    }

    /// <summary>Uses up the drop; seconds since it started.</summary>
    public float Take() { armed = false; return held; }
}

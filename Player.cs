using Android.Graphics;

namespace CSharpArenaGame;

public sealed class DashGhost
{
    public float X;
    public float Y;
    public float Life;
    public float MaxLife;
    public float Radius;
}

public sealed class SlashArc
{
    public float X;
    public float Y;
    public float Angle;
    public float Radius;
    public float SweepDegrees;
    public float Life;
    public float MaxLife;
}

public sealed class Player
{
    public HeroClassDef Hero { get; private set; }

    public float X;
    public float Y;
    public float Radius = 24f;
    public float FacingX = 1f;
    public float FacingY = 0f;

    public float Hp;
    public float MaxHp;
    public float MoveSpeed;
    public float Damage;
    public float AttacksPerSecond;
    public float AttackRange;
    public float AttackSizeScale = 1f;
    public int MultiShotCount = 1;
    public float MagnetRadius = 125f;
    public float DashCooldownDuration;
    public float DashCooldownRemaining;
    public float DashActiveTimer;
    public float DashDirX;
    public float DashDirY;
    public float HpRegenPerSec;

    public float AttackCooldownRemaining;
    public float HitFlashTimer;
    public float InvulnerableTimer;
    public float WalkAnimTime;

    public int Level = 1;
    public int Xp;
    public int XpToNext = 35;

    public readonly List<DashGhost> DashGhosts = [];
    public readonly List<SlashArc> SlashArcs = [];

    public Player(HeroClassDef hero, float startX, float startY)
    {
        Hero = hero;
        X = startX;
        Y = startY;
        MaxHp = hero.MaxHp;
        Hp = hero.MaxHp;
        MoveSpeed = hero.MoveSpeed;
        Damage = hero.Damage;
        AttacksPerSecond = hero.AttacksPerSecond;
        AttackRange = hero.AttackRange;
        DashCooldownDuration = hero.DashCooldown;
    }

    public bool IsDashing => DashActiveTimer > 0f;

    public float DashCooldownProgress =>
        DashCooldownDuration <= 0f ? 1f : Math.Clamp(1f - (DashCooldownRemaining / DashCooldownDuration), 0f, 1f);

    public float FacingAngleRad => MathF.Atan2(FacingY, FacingX);

    public bool TryStartDash(float dirX, float dirY)
    {
        if (DashCooldownRemaining > 0f || DashActiveTimer > 0f)
            return false;

        float len = MathF.Sqrt(dirX * dirX + dirY * dirY);
        if (len > 0.1f)
        {
            DashDirX = dirX / len;
            DashDirY = dirY / len;
        }
        else
        {
            DashDirX = FacingX;
            DashDirY = FacingY;
        }

        FacingX = DashDirX;
        FacingY = DashDirY;
        DashActiveTimer = Hero.Type == HeroClassType.Warrior ? 0.19f : 0.16f;
        InvulnerableTimer = MathF.Max(InvulnerableTimer, DashActiveTimer + 0.08f);
        DashCooldownRemaining = DashCooldownDuration;
        return true;
    }

    public void UpdateTimers(float dt)
    {
        if (DashCooldownRemaining > 0f)
            DashCooldownRemaining = MathF.Max(0f, DashCooldownRemaining - dt);
        if (AttackCooldownRemaining > 0f)
            AttackCooldownRemaining = MathF.Max(0f, AttackCooldownRemaining - dt);
        if (HitFlashTimer > 0f)
            HitFlashTimer = MathF.Max(0f, HitFlashTimer - dt);
        if (InvulnerableTimer > 0f)
            InvulnerableTimer = MathF.Max(0f, InvulnerableTimer - dt);

        if (HpRegenPerSec > 0f && Hp > 0f && Hp < MaxHp)
        {
            Hp = MathF.Min(MaxHp, Hp + HpRegenPerSec * dt);
        }

        for (int i = DashGhosts.Count - 1; i >= 0; i--)
        {
            DashGhosts[i].Life -= dt;
            if (DashGhosts[i].Life <= 0f)
                DashGhosts.RemoveAt(i);
        }

        for (int i = SlashArcs.Count - 1; i >= 0; i--)
        {
            SlashArcs[i].Life -= dt;
            if (SlashArcs[i].Life <= 0f)
                SlashArcs.RemoveAt(i);
        }
    }

    public bool TakeDamage(float amount)
    {
        if (InvulnerableTimer > 0f || Hp <= 0f)
            return false;

        Hp = MathF.Max(0f, Hp - amount);
        HitFlashTimer = 0.16f;
        InvulnerableTimer = 0.35f;
        return true;
    }

    public bool AddXp(int amount)
    {
        Xp += amount;
        if (Xp >= XpToNext)
        {
            Xp -= XpToNext;
            Level++;
            XpToNext = (int)MathF.Round(XpToNext * 1.32f + 16f);
            return true;
        }
        return false;
    }
}

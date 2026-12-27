using Android.Graphics;

namespace CSharpArenaGame;

public sealed class Projectile
{
    public float X;
    public float Y;
    public float Vx;
    public float Vy;
    public float Radius;
    public float Damage;
    public float RemainingRange;
    public bool IsMageOrb;
    public float SplashRadius;
    public int PierceRemaining;
    public Color FillColor;
    public Color GlowColor;
    public readonly HashSet<Enemy> HitEnemies = [];
    public bool Remove;
}

public sealed class ExplosionRing
{
    public float X;
    public float Y;
    public float MaxRadius;
    public float Life;
    public float MaxLife;
    public Color RingColor;
}

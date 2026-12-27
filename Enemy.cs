using Android.Graphics;

namespace CSharpArenaGame;

public enum EnemyType
{
    Normal,
    Fast,
    Tank
}

public sealed class Enemy
{
    public EnemyType Type;
    public float X;
    public float Y;
    public float Radius;
    public float Hp;
    public float MaxHp;
    public float MoveSpeed;
    public float ContactDamage;
    public int XpValue;
    public float HitFlashTimer;
    public float KnockbackX;
    public float KnockbackY;
    public float Angle;
    public Color FillColor;
    public Color StrokeColor;

    public bool IsDead => Hp <= 0f;

    public static Enemy Create(EnemyType type, float x, float y, int wave)
    {
        float waveHpScale = 1f + (wave - 1) * 0.16f;
        float waveSpeedScale = 1f + MathF.Min((wave - 1) * 0.03f, 0.35f);
        float waveDmgScale = 1f + (wave - 1) * 0.10f;

        return type switch
        {
            EnemyType.Fast => new Enemy
            {
                Type = EnemyType.Fast,
                X = x,
                Y = y,
                Radius = 15f,
                MaxHp = 32f * waveHpScale,
                Hp = 32f * waveHpScale,
                MoveSpeed = 198f * waveSpeedScale,
                ContactDamage = 10f * waveDmgScale,
                XpValue = 11,
                FillColor = Color.ParseColor("#EAB308"),
                StrokeColor = Color.ParseColor("#FEF08A")
            },
            EnemyType.Tank => new Enemy
            {
                Type = EnemyType.Tank,
                X = x,
                Y = y,
                Radius = 31f,
                MaxHp = 150f * waveHpScale,
                Hp = 150f * waveHpScale,
                MoveSpeed = 88f * waveSpeedScale,
                ContactDamage = 24f * waveDmgScale,
                XpValue = 28,
                FillColor = Color.ParseColor("#B91C1C"),
                StrokeColor = Color.ParseColor("#FCA5A5")
            },
            _ => new Enemy
            {
                Type = EnemyType.Normal,
                X = x,
                Y = y,
                Radius = 21f,
                MaxHp = 58f * waveHpScale,
                Hp = 58f * waveHpScale,
                MoveSpeed = 132f * waveSpeedScale,
                ContactDamage = 14f * waveDmgScale,
                XpValue = 14,
                FillColor = Color.ParseColor("#EF4444"),
                StrokeColor = Color.ParseColor("#FECACA")
            }
        };
    }

    public void ApplyDamage(float amount, float kbDirX, float kbDirY, float kbForce)
    {
        Hp -= amount;
        HitFlashTimer = 0.11f;
        float resist = Type == EnemyType.Tank ? 0.35f : (Type == EnemyType.Fast ? 1.1f : 0.8f);
        KnockbackX += kbDirX * kbForce * resist;
        KnockbackY += kbDirY * kbForce * resist;
    }
}

using Android.Graphics;

namespace CSharpArenaGame;

public enum HeroClassType
{
    Warrior,
    Ranger,
    Mage
}

public sealed class HeroClassDef
{
    public HeroClassType Type { get; init; }
    public string Name { get; init; } = "";
    public string Subtitle { get; init; } = "";
    public string AttackDesc { get; init; } = "";
    public float MaxHp { get; init; }
    public float MoveSpeed { get; init; }
    public float Damage { get; init; }
    public float AttacksPerSecond { get; init; }
    public float AttackRange { get; init; }
    public float ProjectileSpeed { get; init; }
    public float DashCooldown { get; init; }
    public float DashDistance { get; init; }
    public float HpRating { get; init; }
    public float AttackRating { get; init; }
    public float SpeedRating { get; init; }
    public Color AccentColor { get; init; }
    public Color SecondaryColor { get; init; }

    public static HeroClassDef Get(HeroClassType type) => type switch
    {
        HeroClassType.Warrior => new HeroClassDef
        {
            Type = HeroClassType.Warrior,
            Name = "Воин",
            Subtitle = "Ближний бой • Стойкость",
            AttackDesc = "Широкая дуга удара",
            MaxHp = 180f,
            MoveSpeed = 290f,
            Damage = 36f,
            AttacksPerSecond = 1.65f,
            AttackRange = 148f,
            ProjectileSpeed = 0f,
            DashCooldown = 2.4f,
            DashDistance = 240f,
            HpRating = 0.95f,
            AttackRating = 0.80f,
            SpeedRating = 0.62f,
            AccentColor = Color.ParseColor("#F97316"),
            SecondaryColor = Color.ParseColor("#FDBA74")
        },
        HeroClassType.Ranger => new HeroClassDef
        {
            Type = HeroClassType.Ranger,
            Name = "Стрелок",
            Subtitle = "Дальний бой • Ловкость",
            AttackDesc = "Быстрые болты",
            MaxHp = 115f,
            MoveSpeed = 345f,
            Damage = 21f,
            AttacksPerSecond = 3.2f,
            AttackRange = 540f,
            ProjectileSpeed = 760f,
            DashCooldown = 2.2f,
            DashDistance = 220f,
            HpRating = 0.55f,
            AttackRating = 0.78f,
            SpeedRating = 0.95f,
            AccentColor = Color.ParseColor("#38BDF8"),
            SecondaryColor = Color.ParseColor("#BAE6FD")
        },
        _ => new HeroClassDef
        {
            Type = HeroClassType.Mage,
            Name = "Маг",
            Subtitle = "Стихии • Контроль",
            AttackDesc = "Сферы со взрывом",
            MaxHp = 125f,
            MoveSpeed = 305f,
            Damage = 30f,
            AttacksPerSecond = 1.55f,
            AttackRange = 490f,
            ProjectileSpeed = 520f,
            DashCooldown = 2.6f,
            DashDistance = 210f,
            HpRating = 0.62f,
            AttackRating = 0.94f,
            SpeedRating = 0.72f,
            AccentColor = Color.ParseColor("#A855F7"),
            SecondaryColor = Color.ParseColor("#E9D5FF")
        }
    };

    public static HeroClassDef[] All { get; } =
    [
        Get(HeroClassType.Warrior),
        Get(HeroClassType.Ranger),
        Get(HeroClassType.Mage)
    ];
}

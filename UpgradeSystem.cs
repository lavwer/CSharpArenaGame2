using Android.Graphics;

namespace CSharpArenaGame;

public enum UpgradeType
{
    Damage,
    AttackSpeed,
    MaxHp,
    MoveSpeed,
    MultiShot,
    XpMagnet,
    DashCooldown,
    HpRegen
}

public sealed class UpgradeOption
{
    public UpgradeType Type { get; init; }
    public string Title { get; init; } = "";
    public string Description { get; init; } = "";
    public Color AccentColor { get; init; }
    public int CurrentLevel { get; init; }
}

public sealed class UpgradeSystem
{
    private readonly Dictionary<UpgradeType, int> _levels = [];
    private readonly Random _rng = new();

    public void Reset()
    {
        _levels.Clear();
    }

    public int GetLevel(UpgradeType type) =>
        _levels.TryGetValue(type, out int lvl) ? lvl : 0;

    public List<UpgradeOption> PickRandomChoices(int count = 3)
    {
        var pool = new List<UpgradeType>((UpgradeType[])Enum.GetValues(typeof(UpgradeType)));
        var result = new List<UpgradeOption>(count);

        for (int i = 0; i < count && pool.Count > 0; i++)
        {
            int idx = _rng.Next(pool.Count);
            UpgradeType chosen = pool[idx];
            pool.RemoveAt(idx);
            result.Add(BuildOption(chosen));
        }

        return result;
    }

    public void Apply(Player player, UpgradeType type)
    {
        int nextLevel = GetLevel(type) + 1;
        _levels[type] = nextLevel;

        switch (type)
        {
            case UpgradeType.Damage:
                player.Damage *= 1.22f;
                break;

            case UpgradeType.AttackSpeed:
                player.AttacksPerSecond *= 1.18f;
                break;

            case UpgradeType.MaxHp:
                player.MaxHp += 32f;
                player.Hp = MathF.Min(player.MaxHp, player.Hp + 35f);
                break;

            case UpgradeType.MoveSpeed:
                player.MoveSpeed *= 1.12f;
                break;

            case UpgradeType.MultiShot:
                player.MultiShotCount = Math.Min(player.MultiShotCount + 1, 6);
                player.AttackSizeScale = MathF.Min(player.AttackSizeScale + 0.14f, 1.9f);
                break;

            case UpgradeType.XpMagnet:
                player.MagnetRadius *= 1.45f;
                break;

            case UpgradeType.DashCooldown:
                player.DashCooldownDuration = MathF.Max(0.75f, player.DashCooldownDuration * 0.80f);
                break;

            case UpgradeType.HpRegen:
                player.HpRegenPerSec += 2.2f;
                break;
        }
    }

    private UpgradeOption BuildOption(UpgradeType type)
    {
        int lvl = GetLevel(type);
        return type switch
        {
            UpgradeType.Damage => new UpgradeOption
            {
                Type = type,
                Title = "+Урон",
                Description = "+22% к силе всех атак",
                AccentColor = Color.ParseColor("#F97316"),
                CurrentLevel = lvl
            },
            UpgradeType.AttackSpeed => new UpgradeOption
            {
                Type = type,
                Title = "+Скорость атаки",
                Description = "+18% быстрее удары и выстрелы",
                AccentColor = Color.ParseColor("#FACC15"),
                CurrentLevel = lvl
            },
            UpgradeType.MaxHp => new UpgradeOption
            {
                Type = type,
                Title = "+Макс. здоровье",
                Description = "+32 к макс. HP и лечение +35",
                AccentColor = Color.ParseColor("#EF4444"),
                CurrentLevel = lvl
            },
            UpgradeType.MoveSpeed => new UpgradeOption
            {
                Type = type,
                Title = "+Скорость бега",
                Description = "+12% к скорости передвижения",
                AccentColor = Color.ParseColor("#22C55E"),
                CurrentLevel = lvl
            },
            UpgradeType.MultiShot => new UpgradeOption
            {
                Type = type,
                Title = "+Мульти-выстрел",
                Description = "+1 снаряд / больше радиус атаки",
                AccentColor = Color.ParseColor("#38BDF8"),
                CurrentLevel = lvl
            },
            UpgradeType.XpMagnet => new UpgradeOption
            {
                Type = type,
                Title = "+Магнит опыта",
                Description = "+45% к радиусу притяжения сфер",
                AccentColor = Color.ParseColor("#06B6D4"),
                CurrentLevel = lvl
            },
            UpgradeType.DashCooldown => new UpgradeOption
            {
                Type = type,
                Title = "+Перезарядка рывка",
                Description = "-20% время восстановления рывка",
                AccentColor = Color.ParseColor("#A855F7"),
                CurrentLevel = lvl
            },
            _ => new UpgradeOption
            {
                Type = type,
                Title = "+Регенерация HP",
                Description = "+2.2 HP каждую секунду",
                AccentColor = Color.ParseColor("#10B981"),
                CurrentLevel = lvl
            }
        };
    }
}

using Android.Graphics;

namespace CSharpArenaGame;

public enum GameState
{
    Start,
    Playing,
    LevelUp,
    Paused,
    GameOver
}

public sealed class GameEngine
{
    public const float ArenaWidth = 2200f;
    public const float ArenaHeight = 1400f;

    public GameState State { get; private set; } = GameState.Start;
    public HeroClassType SelectedHeroType { get; set; } = HeroClassType.Warrior;
    public Player Player { get; private set; }

    public readonly List<Enemy> Enemies = [];
    public readonly List<Projectile> Projectiles = [];
    public readonly List<ExplosionRing> Explosions = [];
    public readonly List<XpGem> XpGems = [];
    public readonly List<FloatingText> FloatingTexts = [];
    public readonly UpgradeSystem Upgrades = new();
    public List<UpgradeOption> CurrentUpgradeChoices { get; private set; } = [];

    public int Wave { get; private set; } = 1;
    public int Kills { get; private set; }
    public float ElapsedSeconds { get; private set; }
    public float ScreenShakeTimer { get; private set; }
    public float ScreenShakeIntensity { get; private set; }
    public bool AutoFireEnabled { get; set; } = true;

    public float CameraX { get; private set; }
    public float CameraY { get; private set; }

    private int _enemiesToSpawnInWave;
    private float _spawnTimer;
    private float _waveBannerTimer;
    private float _dashGhostTimer;
    private int _pendingLevelUps;
    private readonly Random _rng = new();

    public float WaveBannerTimer => _waveBannerTimer;

    public GameEngine()
    {
        Player = new Player(HeroClassDef.Get(SelectedHeroType), ArenaWidth * 0.5f, ArenaHeight * 0.5f);
        CameraX = Player.X;
        CameraY = Player.Y;
    }

    public void StartNewGame(HeroClassType heroType)
    {
        SelectedHeroType = heroType;
        Upgrades.Reset();
        Enemies.Clear();
        Projectiles.Clear();
        Explosions.Clear();
        XpGems.Clear();
        FloatingTexts.Clear();
        CurrentUpgradeChoices.Clear();

        Player = new Player(HeroClassDef.Get(heroType), ArenaWidth * 0.5f, ArenaHeight * 0.5f);
        CameraX = Player.X;
        CameraY = Player.Y;

        Wave = 1;
        Kills = 0;
        ElapsedSeconds = 0f;
        _pendingLevelUps = 0;
        ScreenShakeTimer = 0f;
        StartWave(1);
        State = GameState.Playing;
    }

    public void ReturnToStart()
    {
        State = GameState.Start;
    }

    public void TogglePause()
    {
        if (State == GameState.Playing)
            State = GameState.Paused;
        else if (State == GameState.Paused)
            State = GameState.Playing;
    }

    public void TriggerDash(float inputX, float inputY)
    {
        if (State != GameState.Playing)
            return;
        if (Player.TryStartDash(inputX, inputY))
        {
            SpawnFloatingText("РЫВОК", Player.X, Player.Y - 38f, Player.Hero.SecondaryColor, 0.9f);
        }
    }

    public void SelectUpgrade(int index)
    {
        if (State != GameState.LevelUp || index < 0 || index >= CurrentUpgradeChoices.Count)
            return;

        UpgradeOption chosen = CurrentUpgradeChoices[index];
        Upgrades.Apply(Player, chosen.Type);
        SpawnFloatingText(chosen.Title, Player.X, Player.Y - 46f, chosen.AccentColor, 1.15f);

        _pendingLevelUps = Math.Max(0, _pendingLevelUps - 1);
        if (_pendingLevelUps > 0)
        {
            CurrentUpgradeChoices = Upgrades.PickRandomChoices(3);
            State = GameState.LevelUp;
        }
        else
        {
            CurrentUpgradeChoices.Clear();
            State = GameState.Playing;
        }
    }

    public void Update(float dt, float moveX, float moveY, bool attackHeld)
    {
        if (State != GameState.Playing)
            return;

        dt = Math.Clamp(dt, 0f, 0.05f);
        ElapsedSeconds += dt;

        if (_waveBannerTimer > 0f)
            _waveBannerTimer = MathF.Max(0f, _waveBannerTimer - dt);

        if (ScreenShakeTimer > 0f)
        {
            ScreenShakeTimer = MathF.Max(0f, ScreenShakeTimer - dt);
        }

        UpdatePlayer(dt, moveX, moveY);
        UpdateAttack(attackHeld || AutoFireEnabled);
        UpdateWaveSpawning(dt);
        UpdateProjectiles(dt);
        UpdateEnemies(dt);
        UpdateXpGems(dt);
        UpdateExplosions(dt);
        UpdateFloatingTexts(dt);

        // Smooth camera follow
        float lerp = 1f - MathF.Exp(-8.5f * dt);
        CameraX += (Player.X - CameraX) * lerp;
        CameraY += (Player.Y - CameraY) * lerp;

        if (Player.Hp <= 0f)
        {
            State = GameState.GameOver;
            return;
        }

        if (_pendingLevelUps > 0 && State == GameState.Playing)
        {
            CurrentUpgradeChoices = Upgrades.PickRandomChoices(3);
            State = GameState.LevelUp;
        }
    }

    private void UpdatePlayer(float dt, float moveX, float moveY)
    {
        Player.UpdateTimers(dt);

        if (Player.IsDashing)
        {
            Player.DashActiveTimer -= dt;
            float dashSpeed = Player.Hero.DashDistance / 0.16f;
            Player.X += Player.DashDirX * dashSpeed * dt;
            Player.Y += Player.DashDirY * dashSpeed * dt;

            _dashGhostTimer -= dt;
            if (_dashGhostTimer <= 0f)
            {
                _dashGhostTimer = 0.025f;
                Player.DashGhosts.Add(new DashGhost
                {
                    X = Player.X,
                    Y = Player.Y,
                    Life = 0.22f,
                    MaxLife = 0.22f,
                    Radius = Player.Radius
                });
            }
        }
        else
        {
            float mag = MathF.Sqrt(moveX * moveX + moveY * moveY);
            if (mag > 0.05f)
            {
                float nx = moveX / MathF.Max(1f, mag);
                float ny = moveY / MathF.Max(1f, mag);
                Player.X += nx * Player.MoveSpeed * dt;
                Player.Y += ny * Player.MoveSpeed * dt;
                Player.WalkAnimTime += dt * (4f + mag * 5f);

                // Face movement direction smoothly if no enemy is right next to us
                if (FindNearestEnemy(Player.AttackRange * 1.15f) == null)
                {
                    float len = MathF.Sqrt(nx * nx + ny * ny);
                    if (len > 0.01f)
                    {
                        Player.FacingX = nx / len;
                        Player.FacingY = ny / len;
                    }
                }
            }
        }

        float pad = Player.Radius + 16f;
        Player.X = Math.Clamp(Player.X, pad, ArenaWidth - pad);
        Player.Y = Math.Clamp(Player.Y, pad, ArenaHeight - pad);
    }

    private void UpdateAttack(bool wantsAttack)
    {
        Enemy? target = FindNearestEnemy(Player.AttackRange * 1.15f);
        if (target != null)
        {
            float dx = target.X - Player.X;
            float dy = target.Y - Player.Y;
            float dist = MathF.Sqrt(dx * dx + dy * dy);
            if (dist > 1f)
            {
                Player.FacingX = dx / dist;
                Player.FacingY = dy / dist;
            }
        }

        if (!wantsAttack || Player.AttackCooldownRemaining > 0f)
            return;

        // If auto-fire is active without manual hold, only fire when a target is in range
        if (target == null && AutoFireEnabled && Player.Hero.Type != HeroClassType.Warrior)
            return;
        if (target == null && AutoFireEnabled)
            return;

        PerformAttack();
        Player.AttackCooldownRemaining = 1f / MathF.Max(0.4f, Player.AttacksPerSecond);
    }

    private void PerformAttack()
    {
        float baseAngle = Player.FacingAngleRad;
        int shots = Player.MultiShotCount;

        if (Player.Hero.Type == HeroClassType.Warrior)
        {
            float radius = Player.AttackRange * Player.AttackSizeScale;
            float sweepDeg = MathF.Min(120f + (shots - 1) * 28f, 240f);
            float halfSweepRad = (sweepDeg * 0.5f) * (MathF.PI / 180f);

            Player.SlashArcs.Add(new SlashArc
            {
                X = Player.X,
                Y = Player.Y,
                Angle = baseAngle,
                Radius = radius,
                SweepDegrees = sweepDeg,
                Life = 0.22f,
                MaxLife = 0.22f
            });

            bool hitAny = false;
            foreach (Enemy e in Enemies)
            {
                if (e.IsDead) continue;
                float dx = e.X - Player.X;
                float dy = e.Y - Player.Y;
                float dist = MathF.Sqrt(dx * dx + dy * dy);
                if (dist > radius + e.Radius) continue;

                float angleToEnemy = MathF.Atan2(dy, dx);
                float diff = NormalizeAngleRad(angleToEnemy - baseAngle);
                if (MathF.Abs(diff) <= halfSweepRad || dist < Player.Radius + e.Radius + 24f)
                {
                    float dmg = RollDamage(Player.Damage, out bool isCrit);
                    float nx = dist > 0.01f ? dx / dist : Player.FacingX;
                    float ny = dist > 0.01f ? dy / dist : Player.FacingY;
                    e.ApplyDamage(dmg, nx, ny, 240f);
                    SpawnDamageNumber(dmg, e.X, e.Y - e.Radius - 8f, isCrit);
                    hitAny = true;
                }
            }

            if (hitAny)
            {
                AddScreenShake(0.08f, 6f);
            }
        }
        else if (Player.Hero.Type == HeroClassType.Ranger)
        {
            float spreadRad = shots == 1 ? 0f : 0.14f;
            float startAngle = baseAngle - spreadRad * (shots - 1) * 0.5f;
            for (int i = 0; i < shots; i++)
            {
                float a = startAngle + i * spreadRad;
                Projectiles.Add(new Projectile
                {
                    X = Player.X + MathF.Cos(a) * 26f,
                    Y = Player.Y + MathF.Sin(a) * 26f,
                    Vx = MathF.Cos(a) * Player.Hero.ProjectileSpeed,
                    Vy = MathF.Sin(a) * Player.Hero.ProjectileSpeed,
                    Radius = 7.5f * MathF.Min(Player.AttackSizeScale, 1.5f),
                    Damage = Player.Damage,
                    RemainingRange = Player.AttackRange,
                    IsMageOrb = false,
                    PierceRemaining = 0,
                    FillColor = Color.ParseColor("#E0F2FE"),
                    GlowColor = Player.Hero.AccentColor
                });
            }
        }
        else // Mage
        {
            float spreadRad = shots == 1 ? 0f : 0.24f;
            float startAngle = baseAngle - spreadRad * (shots - 1) * 0.5f;
            for (int i = 0; i < shots; i++)
            {
                float a = startAngle + i * spreadRad;
                Projectiles.Add(new Projectile
                {
                    X = Player.X + MathF.Cos(a) * 28f,
                    Y = Player.Y + MathF.Sin(a) * 28f,
                    Vx = MathF.Cos(a) * Player.Hero.ProjectileSpeed,
                    Vy = MathF.Sin(a) * Player.Hero.ProjectileSpeed,
                    Radius = 13f * MathF.Min(Player.AttackSizeScale, 1.6f),
                    Damage = Player.Damage,
                    RemainingRange = Player.AttackRange,
                    IsMageOrb = true,
                    SplashRadius = 86f * Player.AttackSizeScale,
                    PierceRemaining = 1,
                    FillColor = Color.ParseColor("#F3E8FF"),
                    GlowColor = Player.Hero.AccentColor
                });
            }
        }
    }

    private float RollDamage(float baseDamage, out bool isCrit)
    {
        isCrit = _rng.NextDouble() < 0.14;
        float variance = 0.92f + (float)_rng.NextDouble() * 0.16f;
        return baseDamage * variance * (isCrit ? 1.6f : 1f);
    }

    private void StartWave(int waveNum)
    {
        Wave = waveNum;
        _enemiesToSpawnInWave = 7 + waveNum * 4;
        _spawnTimer = 0.35f;
        _waveBannerTimer = 2.0f;
    }

    private void UpdateWaveSpawning(float dt)
    {
        if (_enemiesToSpawnInWave > 0)
        {
            _spawnTimer -= dt;
            if (_spawnTimer <= 0f)
            {
                int batch = Math.Min(_enemiesToSpawnInWave, Wave >= 4 ? 3 : (Wave >= 2 ? 2 : 1));
                for (int i = 0; i < batch; i++)
                {
                    SpawnEnemy();
                    _enemiesToSpawnInWave--;
                }
                _spawnTimer = MathF.Max(0.45f, 1.35f - Wave * 0.08f);
            }
        }
        else if (Enemies.Count == 0)
        {
            StartWave(Wave + 1);
            // Small breather heal on wave clear
            float heal = 15f;
            if (Player.Hp < Player.MaxHp)
            {
                Player.Hp = MathF.Min(Player.MaxHp, Player.Hp + heal);
                SpawnFloatingText($"+{(int)heal} HP", Player.X, Player.Y - 40f, Color.ParseColor("#4ADE80"), 1.0f);
            }
        }
    }

    private void SpawnEnemy()
    {
        // Spawn in a ring around player, clamped inside arena
        float angle = (float)(_rng.NextDouble() * Math.PI * 2.0);
        float distance = 520f + (float)_rng.NextDouble() * 240f;
        float sx = Math.Clamp(Player.X + MathF.Cos(angle) * distance, 50f, ArenaWidth - 50f);
        float sy = Math.Clamp(Player.Y + MathF.Sin(angle) * distance, 50f, ArenaHeight - 50f);

        // Keep away from immediate player position if clamped near corner
        float dx = sx - Player.X;
        float dy = sy - Player.Y;
        if (dx * dx + dy * dy < 320f * 320f)
        {
            sx = Player.X < ArenaWidth * 0.5f ? ArenaWidth - 90f : 90f;
            sy = Player.Y < ArenaHeight * 0.5f ? ArenaHeight - 90f : 90f;
        }

        double roll = _rng.NextDouble();
        EnemyType type;
        if (Wave >= 3 && roll < Math.Min(0.24, 0.08 + Wave * 0.02))
            type = EnemyType.Tank;
        else if (Wave >= 2 && roll < 0.45)
            type = EnemyType.Fast;
        else
            type = EnemyType.Normal;

        Enemies.Add(Enemy.Create(type, sx, sy, Wave));
    }

    private void UpdateProjectiles(float dt)
    {
        for (int i = Projectiles.Count - 1; i >= 0; i--)
        {
            Projectile p = Projectiles[i];
            float dx = p.Vx * dt;
            float dy = p.Vy * dt;
            p.X += dx;
            p.Y += dy;
            p.RemainingRange -= MathF.Sqrt(dx * dx + dy * dy);

            if (p.RemainingRange <= 0f || p.X < 0f || p.X > ArenaWidth || p.Y < 0f || p.Y > ArenaHeight)
            {
                if (p.IsMageOrb)
                    TriggerMageSplash(p);
                Projectiles.RemoveAt(i);
                continue;
            }

            foreach (Enemy e in Enemies)
            {
                if (e.IsDead || p.HitEnemies.Contains(e)) continue;

                float ex = e.X - p.X;
                float ey = e.Y - p.Y;
                float hitDist = e.Radius + p.Radius;
                if (ex * ex + ey * ey <= hitDist * hitDist)
                {
                    p.HitEnemies.Add(e);
                    float dmg = RollDamage(p.Damage, out bool isCrit);
                    float spd = MathF.Sqrt(p.Vx * p.Vx + p.Vy * p.Vy);
                    float nx = spd > 0.01f ? p.Vx / spd : 0f;
                    float ny = spd > 0.01f ? p.Vy / spd : 0f;

                    e.ApplyDamage(dmg, nx, ny, p.IsMageOrb ? 140f : 110f);
                    SpawnDamageNumber(dmg, e.X, e.Y - e.Radius - 6f, isCrit);

                    if (p.IsMageOrb)
                    {
                        TriggerMageSplash(p, e);
                    }

                    if (p.PierceRemaining > 0)
                    {
                        p.PierceRemaining--;
                    }
                    else
                    {
                        p.Remove = true;
                        break;
                    }
                }
            }

            if (p.Remove)
                Projectiles.RemoveAt(i);
        }
    }

    private void TriggerMageSplash(Projectile p, Enemy? directHit = null)
    {
        Explosions.Add(new ExplosionRing
        {
            X = p.X,
            Y = p.Y,
            MaxRadius = p.SplashRadius,
            Life = 0.25f,
            MaxLife = 0.25f,
            RingColor = p.GlowColor
        });

        float splashDmgBase = p.Damage * 0.55f;
        foreach (Enemy e in Enemies)
        {
            if (e.IsDead || e == directHit) continue;
            float dx = e.X - p.X;
            float dy = e.Y - p.Y;
            float dist = MathF.Sqrt(dx * dx + dy * dy);
            if (dist <= p.SplashRadius + e.Radius)
            {
                float nx = dist > 0.01f ? dx / dist : 0f;
                float ny = dist > 0.01f ? dy / dist : 0f;
                e.ApplyDamage(splashDmgBase, nx, ny, 90f);
                SpawnDamageNumber(splashDmgBase, e.X, e.Y - e.Radius - 4f, false);
            }
        }
    }

    private void UpdateEnemies(float dt)
    {
        for (int i = Enemies.Count - 1; i >= 0; i--)
        {
            Enemy e = Enemies[i];
            if (e.IsDead)
            {
                Kills++;
                SpawnXpGem(e.X, e.Y, e.XpValue);
                Enemies.RemoveAt(i);
                continue;
            }

            if (e.HitFlashTimer > 0f)
                e.HitFlashTimer = MathF.Max(0f, e.HitFlashTimer - dt);

            float dx = Player.X - e.X;
            float dy = Player.Y - e.Y;
            float dist = MathF.Sqrt(dx * dx + dy * dy);
            if (dist > 0.1f)
            {
                float nx = dx / dist;
                float ny = dy / dist;
                e.X += nx * e.MoveSpeed * dt;
                e.Y += ny * e.MoveSpeed * dt;
                e.Angle = MathF.Atan2(ny, nx);
            }

            // Soft separation from other enemies
            for (int j = i - 1; j >= 0; j--)
            {
                Enemy other = Enemies[j];
                float sx = e.X - other.X;
                float sy = e.Y - other.Y;
                float sDistSq = sx * sx + sy * sy;
                float minDist = e.Radius + other.Radius + 2f;
                if (sDistSq > 0.01f && sDistSq < minDist * minDist)
                {
                    float sDist = MathF.Sqrt(sDistSq);
                    float push = (minDist - sDist) * 0.5f;
                    float px = (sx / sDist) * push;
                    float py = (sy / sDist) * push;
                    e.X += px;
                    e.Y += py;
                    other.X -= px;
                    other.Y -= py;
                }
            }

            // Apply knockback decay
            e.X += e.KnockbackX * dt;
            e.Y += e.KnockbackY * dt;
            float kbDecay = MathF.Exp(-9f * dt);
            e.KnockbackX *= kbDecay;
            e.KnockbackY *= kbDecay;

            // Clamp inside arena
            float pad = e.Radius + 10f;
            e.X = Math.Clamp(e.X, pad, ArenaWidth - pad);
            e.Y = Math.Clamp(e.Y, pad, ArenaHeight - pad);

            // Check collision with player
            float pdx = Player.X - e.X;
            float pdy = Player.Y - e.Y;
            float pDistSq = pdx * pdx + pdy * pdy;
            float hitRadius = Player.Radius + e.Radius - 3f;
            if (pDistSq <= hitRadius * hitRadius)
            {
                if (Player.TakeDamage(e.ContactDamage))
                {
                    AddScreenShake(0.16f, 10f);
                    SpawnFloatingText($"-{(int)MathF.Round(e.ContactDamage)}", Player.X, Player.Y - 34f, Color.ParseColor("#FB7185"), 1.05f);
                }
            }
        }
    }

    private void SpawnXpGem(float x, float y, int value)
    {
        float angle = (float)(_rng.NextDouble() * Math.PI * 2.0);
        XpGems.Add(new XpGem
        {
            X = x,
            Y = y,
            Value = value,
            DriftX = MathF.Cos(angle) * 45f,
            DriftY = MathF.Sin(angle) * 45f,
            Radius = value >= 24 ? 10.5f : 8f
        });
    }

    private void UpdateXpGems(float dt)
    {
        for (int i = XpGems.Count - 1; i >= 0; i--)
        {
            XpGem gem = XpGems[i];
            gem.Age += dt;

            if (gem.Age < 0.25f)
            {
                gem.X += gem.DriftX * dt;
                gem.Y += gem.DriftY * dt;
                gem.DriftX *= 0.90f;
                gem.DriftY *= 0.90f;
            }

            float dx = Player.X - gem.X;
            float dy = Player.Y - gem.Y;
            float dist = MathF.Sqrt(dx * dx + dy * dy);

            if (dist <= Player.MagnetRadius)
            {
                gem.IsMagnetized = true;
            }

            if (gem.IsMagnetized && dist > 1f)
            {
                float pullSpeed = 480f + MathF.Max(0f, Player.MagnetRadius - dist) * 2.2f;
                gem.X += (dx / dist) * pullSpeed * dt;
                gem.Y += (dy / dist) * pullSpeed * dt;
            }

            if (dist <= Player.Radius + gem.Radius + 8f)
            {
                if (Player.AddXp(gem.Value))
                {
                    _pendingLevelUps++;
                    SpawnFloatingText($"УРОВЕНЬ {Player.Level}!", Player.X, Player.Y - 52f, Color.ParseColor("#38BDF8"), 1.3f);
                }
                XpGems.RemoveAt(i);
            }
        }
    }

    private void UpdateExplosions(float dt)
    {
        for (int i = Explosions.Count - 1; i >= 0; i--)
        {
            Explosions[i].Life -= dt;
            if (Explosions[i].Life <= 0f)
                Explosions.RemoveAt(i);
        }
    }

    private void UpdateFloatingTexts(float dt)
    {
        for (int i = FloatingTexts.Count - 1; i >= 0; i--)
        {
            FloatingText ft = FloatingTexts[i];
            ft.Y += ft.Vy * dt;
            ft.Vy *= 0.94f;
            ft.Life -= dt;
            if (ft.Life <= 0f)
                FloatingTexts.RemoveAt(i);
        }
    }

    private void SpawnDamageNumber(float dmg, float x, float y, bool isCrit)
    {
        int val = Math.Max(1, (int)MathF.Round(dmg));
        string label = isCrit ? $"{val}!" : val.ToString();
        Color color = isCrit ? Color.ParseColor("#FACC15") : Color.ParseColor("#F8FAFC");
        float ox = ((float)_rng.NextDouble() - 0.5f) * 16f;
        SpawnFloatingText(label, x + ox, y, color, isCrit ? 1.25f : 0.95f);
    }

    private void SpawnFloatingText(string text, float x, float y, Color color, float scale)
    {
        FloatingTexts.Add(new FloatingText
        {
            Text = text,
            X = x,
            Y = y,
            Life = 0.68f,
            MaxLife = 0.68f,
            Scale = scale,
            TextColor = color
        });
    }

    private void AddScreenShake(float duration, float intensity)
    {
        ScreenShakeTimer = MathF.Max(ScreenShakeTimer, duration);
        ScreenShakeIntensity = MathF.Max(ScreenShakeIntensity, intensity);
    }

    private Enemy? FindNearestEnemy(float maxRange)
    {
        Enemy? best = null;
        float bestDistSq = maxRange * maxRange;
        foreach (Enemy e in Enemies)
        {
            if (e.IsDead) continue;
            float dx = e.X - Player.X;
            float dy = e.Y - Player.Y;
            float dSq = dx * dx + dy * dy;
            if (dSq < bestDistSq)
            {
                bestDistSq = dSq;
                best = e;
            }
        }
        return best;
    }

    private static float NormalizeAngleRad(float angle)
    {
        while (angle > MathF.PI) angle -= MathF.PI * 2f;
        while (angle < -MathF.PI) angle += MathF.PI * 2f;
        return angle;
    }
}

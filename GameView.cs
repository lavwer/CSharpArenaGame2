using System.Diagnostics;
using Android.Content;
using Android.Graphics;
using Android.Views;
using Java.Lang;

namespace CSharpArenaGame;

public sealed class GameView : View, IRunnable
{
    private readonly GameEngine _engine = new();
    private readonly Stopwatch _stopwatch = new();
    private readonly Random _rng = new();
    private bool _running;

    private int _w = 1920;
    private int _h = 1080;

    // Reusable Paint & Geometry objects (zero per-frame GC spikes)
    private readonly Paint _fillPaint = new(PaintFlags.AntiAlias);
    private readonly Paint _strokePaint = new(PaintFlags.AntiAlias);
    private readonly Paint _textPaint = new(PaintFlags.AntiAlias);
    private readonly RectF _rect = new();
    private readonly Android.Graphics.Path _path = new();
    private readonly Typeface? _boldTypeface = Typeface.Create(Typeface.SansSerif, TypefaceStyle.Bold);
    private readonly Typeface? _normalTypeface = Typeface.Create(Typeface.SansSerif, TypefaceStyle.Normal);

    // Colors
    private readonly Color _bgDark = Color.ParseColor("#0B1120");
    private readonly Color _gridColor = Color.ParseColor("#16213A");
    private readonly Color _panelBg = Color.ParseColor("#111B2E");
    private readonly Color _panelBorder = Color.ParseColor("#263554");
    private readonly Color _textPrimary = Color.ParseColor("#F8FAFC");
    private readonly Color _textMuted = Color.ParseColor("#94A3B8");
    private readonly Color _xpColor = Color.ParseColor("#38BDF8");
    private readonly Color _hpColor = Color.ParseColor("#F43F5E");

    // Touch controls state
    private int _joyPointerId = -1;
    private float _joyOriginX;
    private float _joyOriginY;
    private float _joyCurX;
    private float _joyCurY;
    private float _joyVecX;
    private float _joyVecY;
    private float _joyMaxRadius = 110f;

    private int _attackPointerId = -1;
    private bool _attackHeld;

    // UI Hitboxes (computed dynamically on layout/draw)
    private readonly RectF[] _heroCards = [new(), new(), new()];
    private readonly RectF _startBtnRect = new();
    private readonly RectF[] _upgradeCards = [new(), new(), new()];
    private readonly RectF _pauseBtnRect = new();
    private readonly RectF _autoBtnRect = new();
    private readonly RectF _resumeBtnRect = new();
    private readonly RectF _restartBtnRect = new();
    private readonly RectF _heroesBtnRect = new();

    private float _attackBtnCx;
    private float _attackBtnCy;
    private float _attackBtnR;

    private float _dashBtnCx;
    private float _dashBtnCy;
    private float _dashBtnR;

    public GameView(Context context) : base(context)
    {
        Focusable = true;
        FocusableInTouchMode = true;
        _fillPaint.SetStyle(Paint.Style.Fill);
        _strokePaint.SetStyle(Paint.Style.Stroke);
        _textPaint.SetTypeface(_boldTypeface);
    }

    public void ResumeLoop()
    {
        if (_running) return;
        _running = true;
        _stopwatch.Restart();
        PostOnAnimation(this);
    }

    public void PauseLoop()
    {
        _running = false;
        RemoveCallbacks(this);
        _stopwatch.Stop();
        if (_engine.State == GameState.Playing)
            _engine.TogglePause();
    }

    public void Run()
    {
        if (!_running) return;

        float dt = (float)_stopwatch.Elapsed.TotalSeconds;
        _stopwatch.Restart();
        dt = System.Math.Clamp(dt, 0f, 0.05f);

        _engine.Update(dt, _joyVecX, _joyVecY, _attackHeld);
        Invalidate();

        if (_running)
            PostOnAnimation(this);
    }

    protected override void OnSizeChanged(int w, int h, int oldw, int oldh)
    {
        base.OnSizeChanged(w, h, oldw, oldh);
        if (w > 0 && h > 0)
        {
            _w = w;
            _h = h;
            ComputeLayout();
        }
    }

    private void ComputeLayout()
    {
        float s = _h / 1080f;

        // Joystick radius
        _joyMaxRadius = 115f * s;

        // Right-side combat buttons
        _attackBtnR = 96f * s;
        _attackBtnCx = _w - 165f * s;
        _attackBtnCy = _h - 175f * s;

        _dashBtnR = 72f * s;
        _dashBtnCx = _w - 355f * s;
        _dashBtnCy = _h - 125f * s;

        _autoBtnRect.Set(
            _attackBtnCx - 76f * s,
            _attackBtnCy - _attackBtnR - 72f * s,
            _attackBtnCx + 76f * s,
            _attackBtnCy - _attackBtnR - 20f * s
        );

        // Pause button (top-right)
        _pauseBtnRect.Set(_w - 104f * s, 28f * s, _w - 32f * s, 94f * s);

        // Hero select cards (Start screen)
        float cardGap = 34f * s;
        float totalCardW = System.Math.Min(_w * 0.84f, 1320f * s);
        float cardW = (totalCardW - cardGap * 2f) / 3f;
        float cardH = 420f * s;
        float startX = (_w - totalCardW) * 0.5f;
        float cardTop = 275f * s;
        for (int i = 0; i < 3; i++)
        {
            float left = startX + i * (cardW + cardGap);
            _heroCards[i].Set(left, cardTop, left + cardW, cardTop + cardH);
        }

        float btnW = 360f * s;
        float btnH = 92f * s;
        _startBtnRect.Set((_w - btnW) * 0.5f, cardTop + cardH + 56f * s, (_w + btnW) * 0.5f, cardTop + cardH + 56f * s + btnH);

        // Upgrade cards (Level-Up screen)
        float upGap = 32f * s;
        float upTotalW = System.Math.Min(_w * 0.86f, 1340f * s);
        float upW = (upTotalW - upGap * 2f) / 3f;
        float upH = 380f * s;
        float upStartX = (_w - upTotalW) * 0.5f;
        float upTop = (_h - upH) * 0.5f + 45f * s;
        for (int i = 0; i < 3; i++)
        {
            float left = upStartX + i * (upW + upGap);
            _upgradeCards[i].Set(left, upTop, left + upW, upTop + upH);
        }

        // Pause / GameOver buttons
        float modalBtnW = 330f * s;
        float modalBtnH = 82f * s;
        float centerY = _h * 0.5f;
        _resumeBtnRect.Set((_w - modalBtnW) * 0.5f, centerY - 20f * s, (_w + modalBtnW) * 0.5f, centerY - 20f * s + modalBtnH);
        _restartBtnRect.Set((_w - modalBtnW) * 0.5f, centerY + 84f * s, (_w + modalBtnW) * 0.5f, centerY + 84f * s + modalBtnH);
        _heroesBtnRect.Set((_w - modalBtnW) * 0.5f, centerY + 188f * s, (_w + modalBtnW) * 0.5f, centerY + 188f * s + modalBtnH);
    }

    protected override void OnDraw(Canvas? canvas)
    {
        if (canvas == null) return;
        base.OnDraw(canvas);

        canvas.DrawColor(_bgDark);

        if (_engine.State == GameState.Start)
        {
            DrawAmbientStartBg(canvas);
            DrawStartScreen(canvas);
            return;
        }

        // Draw live arena world
        canvas.Save();
        float shakeX = 0f;
        float shakeY = 0f;
        if (_engine.ScreenShakeTimer > 0f)
        {
            float mag = _engine.ScreenShakeIntensity * (_engine.ScreenShakeTimer / 0.16f);
            shakeX = ((float)_rng.NextDouble() - 0.5f) * 2f * mag;
            shakeY = ((float)_rng.NextDouble() - 0.5f) * 2f * mag;
        }

        float camOffsetX = _w * 0.5f - _engine.CameraX + shakeX;
        float camOffsetY = _h * 0.5f - _engine.CameraY + shakeY;
        canvas.Translate(camOffsetX, camOffsetY);

        DrawArenaGrid(canvas);
        DrawXpGems(canvas);
        DrawExplosions(canvas);
        DrawSlashArcs(canvas);
        DrawDashGhosts(canvas);
        DrawEnemies(canvas);
        DrawProjectiles(canvas);
        DrawPlayer(canvas);
        DrawFloatingTexts(canvas);

        canvas.Restore();

        // Screen-space HUD & controls
        DrawHud(canvas);
        if (_engine.State == GameState.Playing)
        {
            DrawTouchControls(canvas);
        }
        else if (_engine.State == GameState.LevelUp)
        {
            DrawLevelUpOverlay(canvas);
        }
        else if (_engine.State == GameState.Paused)
        {
            DrawPauseOverlay(canvas);
        }
        else if (_engine.State == GameState.GameOver)
        {
            DrawGameOverOverlay(canvas);
        }
    }

    private void DrawAmbientStartBg(Canvas canvas)
    {
        float step = 90f * (_h / 1080f);
        _strokePaint.Color = _gridColor;
        _strokePaint.StrokeWidth = 2f;
        for (float x = 0f; x < _w; x += step)
            canvas.DrawLine(x, 0f, x, _h, _strokePaint);
        for (float y = 0f; y < _h; y += step)
            canvas.DrawLine(0f, y, _w, y, _strokePaint);

        // Soft accent glow behind selected hero
        HeroClassDef selected = HeroClassDef.Get(_engine.SelectedHeroType);
        _fillPaint.Color = Color.Argb(32, selected.AccentColor.R, selected.AccentColor.G, selected.AccentColor.B);
        canvas.DrawCircle(_w * 0.5f, _h * 0.52f, _h * 0.55f, _fillPaint);
    }

    private void DrawStartScreen(Canvas canvas)
    {
        float s = _h / 1080f;

        // Title
        _textPaint.SetTypeface(_boldTypeface);
        _textPaint.TextAlign = Paint.Align.Center;
        _textPaint.TextSize = 84f * s;
        _textPaint.Color = _textPrimary;
        canvas.DrawText("АРЕНА ГЕРОЕВ", _w * 0.5f, 148f * s, _textPaint);

        _textPaint.SetTypeface(_normalTypeface);
        _textPaint.TextSize = 32f * s;
        _textPaint.Color = _textMuted;
        canvas.DrawText("Выберите класс героя", _w * 0.5f, 206f * s, _textPaint);

        // Hero Cards
        HeroClassDef[] heroes = HeroClassDef.All;
        for (int i = 0; i < heroes.Length; i++)
        {
            HeroClassDef hero = heroes[i];
            RectF card = _heroCards[i];
            bool selected = hero.Type == _engine.SelectedHeroType;

            _fillPaint.Color = selected ? Color.ParseColor("#16233B") : _panelBg;
            canvas.DrawRoundRect(card, 28f * s, 28f * s, _fillPaint);

            _strokePaint.Color = selected ? hero.AccentColor : _panelBorder;
            _strokePaint.StrokeWidth = selected ? 5f * s : 2.5f * s;
            canvas.DrawRoundRect(card, 28f * s, 28f * s, _strokePaint);

            float cx = card.CenterX();
            float iconY = card.Top + 88f * s;

            // Hero avatar circle
            _fillPaint.Color = Color.Argb(45, hero.AccentColor.R, hero.AccentColor.G, hero.AccentColor.B);
            canvas.DrawCircle(cx, iconY, 54f * s, _fillPaint);
            DrawHeroIcon(canvas, hero.Type, cx, iconY, 34f * s, hero.AccentColor, hero.SecondaryColor);

            // Name & role
            _textPaint.SetTypeface(_boldTypeface);
            _textPaint.TextAlign = Paint.Align.Center;
            _textPaint.TextSize = 40f * s;
            _textPaint.Color = selected ? _textPrimary : Color.ParseColor("#E2E8F0");
            canvas.DrawText(hero.Name, cx, card.Top + 186f * s, _textPaint);

            _textPaint.SetTypeface(_normalTypeface);
            _textPaint.TextSize = 22f * s;
            _textPaint.Color = hero.SecondaryColor;
            canvas.DrawText(hero.AttackDesc, cx, card.Top + 224f * s, _textPaint);

            // Stat bars
            float barLeft = card.Left + 34f * s;
            float barRight = card.Right - 34f * s;
            DrawStatBar(canvas, "HP", hero.HpRating, barLeft, barRight, card.Top + 266f * s, Color.ParseColor("#F43F5E"), s);
            DrawStatBar(canvas, "Атака", hero.AttackRating, barLeft, barRight, card.Top + 314f * s, hero.AccentColor, s);
            DrawStatBar(canvas, "Скорость", hero.SpeedRating, barLeft, barRight, card.Top + 362f * s, Color.ParseColor("#22C55E"), s);
        }

        // Play button
        HeroClassDef active = HeroClassDef.Get(_engine.SelectedHeroType);
        _fillPaint.Color = active.AccentColor;
        canvas.DrawRoundRect(_startBtnRect, 46f * s, 46f * s, _fillPaint);

        _textPaint.SetTypeface(_boldTypeface);
        _textPaint.TextAlign = Paint.Align.Center;
        _textPaint.TextSize = 40f * s;
        _textPaint.Color = Color.ParseColor("#0B1120");
        canvas.DrawText("В БОЙ", _startBtnRect.CenterX(), _startBtnRect.CenterY() + 14f * s, _textPaint);
    }

    private void DrawStatBar(Canvas canvas, string label, float value, float left, float right, float y, Color color, float s)
    {
        float labelW = 104f * s;
        _textPaint.SetTypeface(_boldTypeface);
        _textPaint.TextAlign = Paint.Align.Left;
        _textPaint.TextSize = 20f * s;
        _textPaint.Color = _textMuted;
        canvas.DrawText(label, left, y + 6f * s, _textPaint);

        float barL = left + labelW;
        float barW = right - barL;
        _rect.Set(barL, y - 9f * s, right, y + 7f * s);
        _fillPaint.Color = Color.ParseColor("#1E293B");
        canvas.DrawRoundRect(_rect, 8f * s, 8f * s, _fillPaint);

        _rect.Set(barL, y - 9f * s, barL + barW * System.Math.Clamp(value, 0.1f, 1f), y + 7f * s);
        _fillPaint.Color = color;
        canvas.DrawRoundRect(_rect, 8f * s, 8f * s, _fillPaint);
    }

    private void DrawArenaGrid(Canvas canvas)
    {
        float step = 100f;
        _fillPaint.Color = Color.ParseColor("#0D1526");
        canvas.DrawRect(0f, 0f, GameEngine.ArenaWidth, GameEngine.ArenaHeight, _fillPaint);

        _strokePaint.Color = _gridColor;
        _strokePaint.StrokeWidth = 2f;
        for (float x = 0f; x <= GameEngine.ArenaWidth; x += step)
            canvas.DrawLine(x, 0f, x, GameEngine.ArenaHeight, _strokePaint);
        for (float y = 0f; y <= GameEngine.ArenaHeight; y += step)
            canvas.DrawLine(0f, y, GameEngine.ArenaWidth, y, _strokePaint);

        // Glowing center emblem
        _strokePaint.Color = Color.Argb(42, 56, 189, 248);
        _strokePaint.StrokeWidth = 4f;
        canvas.DrawCircle(GameEngine.ArenaWidth * 0.5f, GameEngine.ArenaHeight * 0.5f, 180f, _strokePaint);
        canvas.DrawCircle(GameEngine.ArenaWidth * 0.5f, GameEngine.ArenaHeight * 0.5f, 240f, _strokePaint);

        // Perimeter neon border
        _strokePaint.Color = Color.ParseColor("#38BDF8");
        _strokePaint.StrokeWidth = 6f;
        canvas.DrawRect(3f, 3f, GameEngine.ArenaWidth - 3f, GameEngine.ArenaHeight - 3f, _strokePaint);
    }

    private void DrawXpGems(Canvas canvas)
    {
        foreach (XpGem gem in _engine.XpGems)
        {
            float pulse = 1f + MathF.Sin(gem.Age * 7f) * 0.12f;
            float r = gem.Radius * pulse;

            // Soft glow
            _fillPaint.Color = Color.Argb(65, 56, 189, 248);
            canvas.DrawCircle(gem.X, gem.Y, r * 1.9f, _fillPaint);

            // Diamond shape
            _path.Reset();
            _path.MoveTo(gem.X, gem.Y - r * 1.2f);
            _path.LineTo(gem.X + r, gem.Y);
            _path.LineTo(gem.X, gem.Y + r * 1.2f);
            _path.LineTo(gem.X - r, gem.Y);
            _path.Close();

            _fillPaint.Color = gem.Value >= 24 ? Color.ParseColor("#FACC15") : Color.ParseColor("#38BDF8");
            canvas.DrawPath(_path, _fillPaint);
            _strokePaint.Color = Color.ParseColor("#E0F2FE");
            _strokePaint.StrokeWidth = 2f;
            canvas.DrawPath(_path, _strokePaint);
        }
    }

    private void DrawExplosions(Canvas canvas)
    {
        foreach (ExplosionRing ex in _engine.Explosions)
        {
            float t = 1f - (ex.Life / ex.MaxLife);
            float radius = ex.MaxRadius * (0.35f + 0.65f * t);
            int alpha = (int)((1f - t) * 200f);

            _fillPaint.Color = Color.Argb(alpha / 3, ex.RingColor.R, ex.RingColor.G, ex.RingColor.B);
            canvas.DrawCircle(ex.X, ex.Y, radius, _fillPaint);

            _strokePaint.Color = Color.Argb(alpha, ex.RingColor.R, ex.RingColor.G, ex.RingColor.B);
            _strokePaint.StrokeWidth = 6f * (1f - t * 0.6f);
            canvas.DrawCircle(ex.X, ex.Y, radius, _strokePaint);
        }
    }

    private void DrawSlashArcs(Canvas canvas)
    {
        foreach (SlashArc slash in _engine.Player.SlashArcs)
        {
            float alphaRatio = slash.Life / slash.MaxLife;
            int alpha = (int)(alphaRatio * 235f);
            float centerDeg = slash.Angle * (180f / MathF.PI);
            float startDeg = centerDeg - slash.SweepDegrees * 0.5f;

            _rect.Set(slash.X - slash.Radius, slash.Y - slash.Radius, slash.X + slash.Radius, slash.Y + slash.Radius);

            _fillPaint.Color = Color.Argb((int)(alphaRatio * 75f), 249, 115, 22);
            canvas.DrawArc(_rect, startDeg, slash.SweepDegrees, true, _fillPaint);

            _strokePaint.Color = Color.Argb(alpha, 253, 186, 116);
            _strokePaint.StrokeWidth = 14f * alphaRatio;
            canvas.DrawArc(_rect, startDeg, slash.SweepDegrees, false, _strokePaint);
        }
    }

    private void DrawDashGhosts(Canvas canvas)
    {
        HeroClassDef hero = _engine.Player.Hero;
        foreach (DashGhost g in _engine.Player.DashGhosts)
        {
            int alpha = (int)((g.Life / g.MaxLife) * 110f);
            _fillPaint.Color = Color.Argb(alpha, hero.AccentColor.R, hero.AccentColor.G, hero.AccentColor.B);
            canvas.DrawCircle(g.X, g.Y, g.Radius * 0.92f, _fillPaint);
        }
    }

    private void DrawEnemies(Canvas canvas)
    {
        foreach (Enemy e in _engine.Enemies)
        {
            Color fill = e.HitFlashTimer > 0f ? Color.White : e.FillColor;
            Color stroke = e.HitFlashTimer > 0f ? Color.White : e.StrokeColor;

            // Shadow/glow
            _fillPaint.Color = Color.Argb(55, e.FillColor.R, e.FillColor.G, e.FillColor.B);
            canvas.DrawCircle(e.X, e.Y, e.Radius * 1.28f, _fillPaint);

            if (e.Type == EnemyType.Fast)
            {
                // Dart triangle pointing at player
                _path.Reset();
                float r = e.Radius * 1.25f;
                float a = e.Angle;
                _path.MoveTo(e.X + MathF.Cos(a) * r, e.Y + MathF.Sin(a) * r);
                _path.LineTo(e.X + MathF.Cos(a + 2.35f) * r, e.Y + MathF.Sin(a + 2.35f) * r);
                _path.LineTo(e.X + MathF.Cos(a - 2.35f) * r, e.Y + MathF.Sin(a - 2.35f) * r);
                _path.Close();
                _fillPaint.Color = fill;
                canvas.DrawPath(_path, _fillPaint);
                _strokePaint.Color = stroke;
                _strokePaint.StrokeWidth = 3f;
                canvas.DrawPath(_path, _strokePaint);
            }
            else if (e.Type == EnemyType.Tank)
            {
                // Heavy hexagon
                DrawPolygon(canvas, e.X, e.Y, e.Radius, 6, e.Angle, fill, stroke, 4.5f);
            }
            else
            {
                // Normal enemy rounded square / diamond-circle
                _fillPaint.Color = fill;
                canvas.DrawCircle(e.X, e.Y, e.Radius, _fillPaint);
                _strokePaint.Color = stroke;
                _strokePaint.StrokeWidth = 3.5f;
                canvas.DrawCircle(e.X, e.Y, e.Radius, _strokePaint);
            }

            // Tiny HP bar above damaged enemy
            if (e.Hp < e.MaxHp)
            {
                float bw = e.Radius * 2.1f;
                float bh = 6f;
                float bx = e.X - bw * 0.5f;
                float by = e.Y - e.Radius - 14f;
                _fillPaint.Color = Color.ParseColor("#1E293B");
                canvas.DrawRect(bx, by, bx + bw, by + bh, _fillPaint);
                float ratio = System.Math.Clamp(e.Hp / e.MaxHp, 0f, 1f);
                _fillPaint.Color = Color.ParseColor("#F43F5E");
                canvas.DrawRect(bx, by, bx + bw * ratio, by + bh, _fillPaint);
            }
        }
    }

    private void DrawProjectiles(Canvas canvas)
    {
        foreach (Projectile p in _engine.Projectiles)
        {
            _fillPaint.Color = Color.Argb(90, p.GlowColor.R, p.GlowColor.G, p.GlowColor.B);
            canvas.DrawCircle(p.X, p.Y, p.Radius * 1.9f, _fillPaint);

            _fillPaint.Color = p.FillColor;
            canvas.DrawCircle(p.X, p.Y, p.Radius, _fillPaint);

            _strokePaint.Color = p.GlowColor;
            _strokePaint.StrokeWidth = p.IsMageOrb ? 3.5f : 2.5f;
            canvas.DrawCircle(p.X, p.Y, p.Radius, _strokePaint);
        }
    }

    private void DrawPlayer(Canvas canvas)
    {
        Player p = _engine.Player;
        HeroClassDef hero = p.Hero;

        // Subtle magnet ring hint
        _strokePaint.Color = Color.Argb(22, hero.AccentColor.R, hero.AccentColor.G, hero.AccentColor.B);
        _strokePaint.StrokeWidth = 2f;
        canvas.DrawCircle(p.X, p.Y, p.MagnetRadius, _strokePaint);

        // Ground aura
        _fillPaint.Color = Color.Argb(70, hero.AccentColor.R, hero.AccentColor.G, hero.AccentColor.B);
        canvas.DrawCircle(p.X, p.Y, p.Radius * 1.55f, _fillPaint);

        // Body
        Color bodyColor = p.HitFlashTimer > 0f ? Color.White : hero.AccentColor;
        _fillPaint.Color = bodyColor;
        canvas.DrawCircle(p.X, p.Y, p.Radius, _fillPaint);

        _strokePaint.Color = p.HitFlashTimer > 0f ? Color.White : hero.SecondaryColor;
        _strokePaint.StrokeWidth = 4f;
        canvas.DrawCircle(p.X, p.Y, p.Radius, _strokePaint);

        // Facing weapon indicator
        float tipX = p.X + p.FacingX * (p.Radius + 16f);
        float tipY = p.Y + p.FacingY * (p.Radius + 16f);
        _fillPaint.Color = hero.SecondaryColor;
        canvas.DrawCircle(tipX, tipY, 7f, _fillPaint);

        // Subtle hero class emblem inside body
        DrawHeroIcon(canvas, hero.Type, p.X, p.Y, p.Radius * 0.56f, Color.ParseColor("#0B1120"), Color.ParseColor("#0B1120"));
    }

    private void DrawFloatingTexts(Canvas canvas)
    {
        _textPaint.SetTypeface(_boldTypeface);
        _textPaint.TextAlign = Paint.Align.Center;
        foreach (FloatingText ft in _engine.FloatingTexts)
        {
            float alphaRatio = System.Math.Clamp(ft.Life / ft.MaxLife, 0f, 1f);
            int alpha = (int)(alphaRatio * 255f);
            _textPaint.TextSize = 26f * ft.Scale;
            _textPaint.Color = Color.Argb(alpha, ft.TextColor.R, ft.TextColor.G, ft.TextColor.B);
            canvas.DrawText(ft.Text, ft.X, ft.Y, _textPaint);
        }
    }

    private void DrawHud(Canvas canvas)
    {
        float s = _h / 1080f;
        Player p = _engine.Player;

        // Top-left HP & XP panel
        float barX = 32f * s;
        float barW = 360f * s;

        // HP Bar
        _rect.Set(barX, 28f * s, barX + barW, 64f * s);
        _fillPaint.Color = Color.Argb(215, 15, 23, 42);
        canvas.DrawRoundRect(_rect, 18f * s, 18f * s, _fillPaint);

        float hpRatio = System.Math.Clamp(p.Hp / System.Math.Max(1f, p.MaxHp), 0f, 1f);
        _rect.Set(barX + 4f * s, 32f * s, barX + 4f * s + (barW - 8f * s) * hpRatio, 60f * s);
        _fillPaint.Color = _hpColor;
        canvas.DrawRoundRect(_rect, 14f * s, 14f * s, _fillPaint);

        _textPaint.SetTypeface(_boldTypeface);
        _textPaint.TextAlign = Paint.Align.Center;
        _textPaint.TextSize = 22f * s;
        _textPaint.Color = _textPrimary;
        canvas.DrawText($"HP {(int)MathF.Ceiling(p.Hp)} / {(int)MathF.Round(p.MaxHp)}", barX + barW * 0.5f, 54f * s, _textPaint);

        // XP Bar
        _rect.Set(barX, 74f * s, barX + barW, 100f * s);
        _fillPaint.Color = Color.Argb(215, 15, 23, 42);
        canvas.DrawRoundRect(_rect, 13f * s, 13f * s, _fillPaint);

        float xpRatio = System.Math.Clamp((float)p.Xp / System.Math.Max(1, p.XpToNext), 0f, 1f);
        _rect.Set(barX + 3f * s, 77f * s, barX + 3f * s + (barW - 6f * s) * xpRatio, 97f * s);
        _fillPaint.Color = _xpColor;
        canvas.DrawRoundRect(_rect, 10f * s, 10f * s, _fillPaint);

        _textPaint.TextSize = 18f * s;
        _textPaint.Color = _textPrimary;
        canvas.DrawText($"УР. {p.Level}  ({p.Xp}/{p.XpToNext})", barX + barW * 0.5f, 94f * s, _textPaint);

        // Center Wave badge
        _rect.Set(_w * 0.5f - 120f * s, 24f * s, _w * 0.5f + 120f * s, 76f * s);
        _fillPaint.Color = Color.Argb(210, 15, 23, 42);
        canvas.DrawRoundRect(_rect, 26f * s, 26f * s, _fillPaint);
        _strokePaint.Color = _panelBorder;
        _strokePaint.StrokeWidth = 2.5f * s;
        canvas.DrawRoundRect(_rect, 26f * s, 26f * s, _strokePaint);

        _textPaint.TextAlign = Paint.Align.Center;
        _textPaint.TextSize = 28f * s;
        _textPaint.Color = _textPrimary;
        canvas.DrawText($"ВОЛНА {_engine.Wave}", _w * 0.5f, 60f * s, _textPaint);

        // Right Kills badge
        _rect.Set(_pauseBtnRect.Left - 205f * s, 28f * s, _pauseBtnRect.Left - 18f * s, 82f * s);
        _fillPaint.Color = Color.Argb(210, 15, 23, 42);
        canvas.DrawRoundRect(_rect, 22f * s, 22f * s, _fillPaint);
        _textPaint.TextSize = 24f * s;
        _textPaint.Color = Color.ParseColor("#E2E8F0");
        canvas.DrawText($"Убито: {_engine.Kills}", _rect.CenterX(), _rect.CenterY() + 9f * s, _textPaint);

        // Pause button
        _fillPaint.Color = Color.Argb(215, 15, 23, 42);
        canvas.DrawRoundRect(_pauseBtnRect, 18f * s, 18f * s, _fillPaint);
        _strokePaint.Color = _panelBorder;
        _strokePaint.StrokeWidth = 2.5f * s;
        canvas.DrawRoundRect(_pauseBtnRect, 18f * s, 18f * s, _strokePaint);
        _fillPaint.Color = _textPrimary;
        float pcx = _pauseBtnRect.CenterX();
        float pcy = _pauseBtnRect.CenterY();
        canvas.DrawRect(pcx - 12f * s, pcy - 14f * s, pcx - 4f * s, pcy + 14f * s, _fillPaint);
        canvas.DrawRect(pcx + 4f * s, pcy - 14f * s, pcx + 12f * s, pcy + 14f * s, _fillPaint);

        // Wave start banner
        if (_engine.WaveBannerTimer > 0f && _engine.State == GameState.Playing)
        {
            float alphaR = System.Math.Clamp(_engine.WaveBannerTimer / 0.8f, 0f, 1f);
            _textPaint.TextSize = 54f * s;
            _textPaint.Color = Color.Argb((int)(alphaR * 235f), 250, 204, 21);
            canvas.DrawText($"ВОЛНА {_engine.Wave}", _w * 0.5f, _h * 0.25f, _textPaint);
        }
    }

    private void DrawTouchControls(Canvas canvas)
    {
        float s = _h / 1080f;
        HeroClassDef hero = _engine.Player.Hero;

        // Left dynamic joystick (show faint hint if untouched)
        if (_joyPointerId != -1)
        {
            _fillPaint.Color = Color.Argb(55, 248, 250, 252);
            canvas.DrawCircle(_joyOriginX, _joyOriginY, _joyMaxRadius, _fillPaint);
            _strokePaint.Color = Color.Argb(145, hero.AccentColor.R, hero.AccentColor.G, hero.AccentColor.B);
            _strokePaint.StrokeWidth = 4f * s;
            canvas.DrawCircle(_joyOriginX, _joyOriginY, _joyMaxRadius, _strokePaint);

            _fillPaint.Color = Color.Argb(190, hero.AccentColor.R, hero.AccentColor.G, hero.AccentColor.B);
            canvas.DrawCircle(_joyCurX, _joyCurY, 46f * s, _fillPaint);
        }
        else
        {
            float hx = 175f * s;
            float hy = _h - 175f * s;
            _strokePaint.Color = Color.Argb(60, 148, 163, 184);
            _strokePaint.StrokeWidth = 3f * s;
            canvas.DrawCircle(hx, hy, 82f * s, _strokePaint);
            _fillPaint.Color = Color.Argb(40, 148, 163, 184);
            canvas.DrawCircle(hx, hy, 34f * s, _fillPaint);
        }

        // AUTO toggle pill
        _fillPaint.Color = _engine.AutoFireEnabled ? Color.Argb(220, 16, 185, 129) : Color.Argb(190, 30, 41, 59);
        canvas.DrawRoundRect(_autoBtnRect, 26f * s, 26f * s, _fillPaint);
        _strokePaint.Color = _engine.AutoFireEnabled ? Color.ParseColor("#6EE7B7") : _panelBorder;
        _strokePaint.StrokeWidth = 2.5f * s;
        canvas.DrawRoundRect(_autoBtnRect, 26f * s, 26f * s, _strokePaint);
        _textPaint.TextAlign = Paint.Align.Center;
        _textPaint.TextSize = 20f * s;
        _textPaint.Color = _engine.AutoFireEnabled ? Color.ParseColor("#06281E") : _textMuted;
        canvas.DrawText(_engine.AutoFireEnabled ? "АВТО: ВКЛ" : "АВТО: ВЫКЛ", _autoBtnRect.CenterX(), _autoBtnRect.CenterY() + 7f * s, _textPaint);

        // Attack button
        int atkAlpha = _attackHeld ? 215 : 135;
        _fillPaint.Color = Color.Argb(atkAlpha, hero.AccentColor.R, hero.AccentColor.G, hero.AccentColor.B);
        canvas.DrawCircle(_attackBtnCx, _attackBtnCy, _attackBtnR, _fillPaint);
        _strokePaint.Color = Color.Argb(220, hero.SecondaryColor.R, hero.SecondaryColor.G, hero.SecondaryColor.B);
        _strokePaint.StrokeWidth = 5f * s;
        canvas.DrawCircle(_attackBtnCx, _attackBtnCy, _attackBtnR, _strokePaint);
        _textPaint.TextSize = 26f * s;
        _textPaint.Color = Color.ParseColor("#0B1120");
        canvas.DrawText("АТАКА", _attackBtnCx, _attackBtnCy + 9f * s, _textPaint);

        // Dash button with radial cooldown ring
        float dashReady = _engine.Player.DashCooldownProgress;
        _fillPaint.Color = dashReady >= 1f ? Color.Argb(165, 56, 189, 248) : Color.Argb(135, 30, 41, 59);
        canvas.DrawCircle(_dashBtnCx, _dashBtnCy, _dashBtnR, _fillPaint);

        _rect.Set(_dashBtnCx - _dashBtnR, _dashBtnCy - _dashBtnR, _dashBtnCx + _dashBtnR, _dashBtnCy + _dashBtnR);
        _strokePaint.Color = Color.Argb(85, 148, 163, 184);
        _strokePaint.StrokeWidth = 7f * s;
        canvas.DrawCircle(_dashBtnCx, _dashBtnCy, _dashBtnR, _strokePaint);

        _strokePaint.Color = dashReady >= 1f ? Color.ParseColor("#BAE6FD") : Color.ParseColor("#38BDF8");
        _strokePaint.StrokeWidth = 7f * s;
        canvas.DrawArc(_rect, -90f, 360f * dashReady, false, _strokePaint);

        _textPaint.TextSize = 22f * s;
        _textPaint.Color = dashReady >= 1f ? Color.ParseColor("#0B1120") : _textPrimary;
        string dashLabel = dashReady >= 1f ? "РЫВОК" : $"{_engine.Player.DashCooldownRemaining:0.0}с";
        canvas.DrawText(dashLabel, _dashBtnCx, _dashBtnCy + 8f * s, _textPaint);
    }

    private void DrawLevelUpOverlay(Canvas canvas)
    {
        float s = _h / 1080f;
        canvas.DrawColor(Color.Argb(190, 6, 10, 20));

        _textPaint.SetTypeface(_boldTypeface);
        _textPaint.TextAlign = Paint.Align.Center;
        _textPaint.TextSize = 62f * s;
        _textPaint.Color = Color.ParseColor("#FACC15");
        canvas.DrawText($"НОВЫЙ УРОВЕНЬ {_engine.Player.Level}!", _w * 0.5f, 175f * s, _textPaint);

        _textPaint.SetTypeface(_normalTypeface);
        _textPaint.TextSize = 28f * s;
        _textPaint.Color = _textMuted;
        canvas.DrawText("Выберите одно улучшение", _w * 0.5f, 228f * s, _textPaint);

        List<UpgradeOption> choices = _engine.CurrentUpgradeChoices;
        for (int i = 0; i < choices.Count && i < 3; i++)
        {
            UpgradeOption opt = choices[i];
            RectF card = _upgradeCards[i];

            _fillPaint.Color = _panelBg;
            canvas.DrawRoundRect(card, 28f * s, 28f * s, _fillPaint);
            _strokePaint.Color = opt.AccentColor;
            _strokePaint.StrokeWidth = 4.5f * s;
            canvas.DrawRoundRect(card, 28f * s, 28f * s, _strokePaint);

            float cx = card.CenterX();
            float iconY = card.Top + 105f * s;
            _fillPaint.Color = Color.Argb(45, opt.AccentColor.R, opt.AccentColor.G, opt.AccentColor.B);
            canvas.DrawCircle(cx, iconY, 52f * s, _fillPaint);
            DrawUpgradeIcon(canvas, opt.Type, cx, iconY, 26f * s, opt.AccentColor);

            _textPaint.SetTypeface(_boldTypeface);
            _textPaint.TextSize = 32f * s;
            _textPaint.Color = _textPrimary;
            canvas.DrawText(opt.Title, cx, card.Top + 215f * s, _textPaint);

            _textPaint.SetTypeface(_normalTypeface);
            _textPaint.TextSize = 23f * s;
            _textPaint.Color = _textMuted;
            canvas.DrawText(opt.Description, cx, card.Top + 266f * s, _textPaint);

            string lvlText = opt.CurrentLevel > 0 ? $"Уровень улучшения: {opt.CurrentLevel + 1}" : "Новое улучшение";
            _textPaint.TextSize = 20f * s;
            _textPaint.Color = opt.AccentColor;
            canvas.DrawText(lvlText, cx, card.Bottom - 36f * s, _textPaint);
        }
    }

    private void DrawPauseOverlay(Canvas canvas)
    {
        float s = _h / 1080f;
        canvas.DrawColor(Color.Argb(185, 6, 10, 20));

        _textPaint.SetTypeface(_boldTypeface);
        _textPaint.TextAlign = Paint.Align.Center;
        _textPaint.TextSize = 68f * s;
        _textPaint.Color = _textPrimary;
        canvas.DrawText("ПАУЗА", _w * 0.5f, _h * 0.34f, _textPaint);

        DrawModalButton(canvas, _resumeBtnRect, "ПРОДОЛЖИТЬ", Color.ParseColor("#38BDF8"), Color.ParseColor("#0B1120"), s);
        DrawModalButton(canvas, _restartBtnRect, "ЗАНОВО", Color.ParseColor("#1E293B"), _textPrimary, s);
        DrawModalButton(canvas, _heroesBtnRect, "ГЕРОИ", Color.ParseColor("#1E293B"), _textPrimary, s);
    }

    private void DrawGameOverOverlay(Canvas canvas)
    {
        float s = _h / 1080f;
        canvas.DrawColor(Color.Argb(200, 12, 8, 16));

        _textPaint.SetTypeface(_boldTypeface);
        _textPaint.TextAlign = Paint.Align.Center;
        _textPaint.TextSize = 72f * s;
        _textPaint.Color = Color.ParseColor("#FB7185");
        canvas.DrawText("ПОРАЖЕНИЕ", _w * 0.5f, _h * 0.25f, _textPaint);

        int mins = (int)(_engine.ElapsedSeconds / 60f);
        int secs = (int)(_engine.ElapsedSeconds % 60f);
        _textPaint.SetTypeface(_normalTypeface);
        _textPaint.TextSize = 30f * s;
        _textPaint.Color = Color.ParseColor("#E2E8F0");
        canvas.DrawText($"Волна: {_engine.Wave}   •   Уровень: {_engine.Player.Level}   •   Убито: {_engine.Kills}   •   Время: {mins:00}:{secs:00}",
            _w * 0.5f, _h * 0.35f, _textPaint);

        DrawModalButton(canvas, _restartBtnRect, "ЗАНОВО", _engine.Player.Hero.AccentColor, Color.ParseColor("#0B1120"), s);
        DrawModalButton(canvas, _heroesBtnRect, "ГЕРОИ", Color.ParseColor("#1E293B"), _textPrimary, s);
    }

    private void DrawModalButton(Canvas canvas, RectF rect, string label, Color bg, Color fg, float s)
    {
        _fillPaint.Color = bg;
        canvas.DrawRoundRect(rect, 41f * s, 41f * s, _fillPaint);
        _strokePaint.Color = Color.Argb(90, 248, 250, 252);
        _strokePaint.StrokeWidth = 2.5f * s;
        canvas.DrawRoundRect(rect, 41f * s, 41f * s, _strokePaint);

        _textPaint.SetTypeface(_boldTypeface);
        _textPaint.TextAlign = Paint.Align.Center;
        _textPaint.TextSize = 32f * s;
        _textPaint.Color = fg;
        canvas.DrawText(label, rect.CenterX(), rect.CenterY() + 11f * s, _textPaint);
    }

    private void DrawHeroIcon(Canvas canvas, HeroClassType type, float cx, float cy, float r, Color primary, Color secondary)
    {
        _strokePaint.StrokeWidth = System.Math.Max(3f, r * 0.16f);
        _strokePaint.Color = primary;
        _fillPaint.Color = secondary;

        if (type == HeroClassType.Warrior)
        {
            // Crossed sword silhouette
            canvas.DrawLine(cx - r * 0.7f, cy + r * 0.7f, cx + r * 0.75f, cy - r * 0.75f, _strokePaint);
            canvas.DrawLine(cx - r * 0.55f, cy - r * 0.15f, cx + r * 0.15f, cy + r * 0.55f, _strokePaint);
        }
        else if (type == HeroClassType.Ranger)
        {
            // Arrow pointing right
            canvas.DrawLine(cx - r * 0.8f, cy, cx + r * 0.75f, cy, _strokePaint);
            canvas.DrawLine(cx + r * 0.25f, cy - r * 0.45f, cx + r * 0.75f, cy, _strokePaint);
            canvas.DrawLine(cx + r * 0.25f, cy + r * 0.45f, cx + r * 0.75f, cy, _strokePaint);
        }
        else
        {
            // Arcane diamond star
            _path.Reset();
            _path.MoveTo(cx, cy - r * 0.9f);
            _path.LineTo(cx + r * 0.35f, cy - r * 0.35f);
            _path.LineTo(cx + r * 0.9f, cy);
            _path.LineTo(cx + r * 0.35f, cy + r * 0.35f);
            _path.LineTo(cx, cy + r * 0.9f);
            _path.LineTo(cx - r * 0.35f, cy + r * 0.35f);
            _path.LineTo(cx - r * 0.9f, cy);
            _path.LineTo(cx - r * 0.35f, cy - r * 0.35f);
            _path.Close();
            canvas.DrawPath(_path, _fillPaint);
        }
    }

    private void DrawUpgradeIcon(Canvas canvas, UpgradeType type, float cx, float cy, float r, Color color)
    {
        _strokePaint.Color = color;
        _strokePaint.StrokeWidth = 5f;
        _fillPaint.Color = color;

        switch (type)
        {
            case UpgradeType.Damage:
                canvas.DrawLine(cx - r * 0.7f, cy + r * 0.7f, cx + r * 0.7f, cy - r * 0.7f, _strokePaint);
                canvas.DrawLine(cx - r * 0.4f, cy - r * 0.1f, cx + r * 0.1f, cy + r * 0.4f, _strokePaint);
                break;
            case UpgradeType.AttackSpeed:
                _path.Reset();
                _path.MoveTo(cx + r * 0.2f, cy - r * 0.9f);
                _path.LineTo(cx - r * 0.5f, cy + r * 0.1f);
                _path.LineTo(cx + r * 0.05f, cy + r * 0.1f);
                _path.LineTo(cx - r * 0.2f, cy + r * 0.9f);
                _path.LineTo(cx + r * 0.5f, cy - r * 0.1f);
                _path.LineTo(cx - r * 0.05f, cy - r * 0.1f);
                _path.Close();
                canvas.DrawPath(_path, _fillPaint);
                break;
            case UpgradeType.MaxHp:
            case UpgradeType.HpRegen:
                float w = r * 0.35f;
                canvas.DrawRect(cx - w, cy - r * 0.85f, cx + w, cy + r * 0.85f, _fillPaint);
                canvas.DrawRect(cx - r * 0.85f, cy - w, cx + r * 0.85f, cy + w, _fillPaint);
                break;
            case UpgradeType.MoveSpeed:
                canvas.DrawLine(cx - r * 0.7f, cy - r * 0.45f, cx, cy, _strokePaint);
                canvas.DrawLine(cx - r * 0.7f, cy + r * 0.45f, cx, cy, _strokePaint);
                canvas.DrawLine(cx, cy - r * 0.45f, cx + r * 0.7f, cy, _strokePaint);
                canvas.DrawLine(cx, cy + r * 0.45f, cx + r * 0.7f, cy, _strokePaint);
                break;
            case UpgradeType.MultiShot:
                canvas.DrawCircle(cx - r * 0.55f, cy + r * 0.25f, r * 0.26f, _fillPaint);
                canvas.DrawCircle(cx, cy - r * 0.35f, r * 0.26f, _fillPaint);
                canvas.DrawCircle(cx + r * 0.55f, cy + r * 0.25f, r * 0.26f, _fillPaint);
                break;
            case UpgradeType.XpMagnet:
                _rect.Set(cx - r * 0.65f, cy - r * 0.65f, cx + r * 0.65f, cy + r * 0.65f);
                canvas.DrawArc(_rect, 180f, 180f, false, _strokePaint);
                canvas.DrawLine(cx - r * 0.65f, cy, cx - r * 0.65f, cy + r * 0.6f, _strokePaint);
                canvas.DrawLine(cx + r * 0.65f, cy, cx + r * 0.65f, cy + r * 0.6f, _strokePaint);
                break;
            case UpgradeType.DashCooldown:
                _rect.Set(cx - r * 0.7f, cy - r * 0.7f, cx + r * 0.7f, cy + r * 0.7f);
                canvas.DrawArc(_rect, -90f, 270f, false, _strokePaint);
                break;
        }
    }

    private void DrawPolygon(Canvas canvas, float cx, float cy, float r, int sides, float angleOffset, Color fill, Color stroke, float strokeW)
    {
        _path.Reset();
        for (int i = 0; i < sides; i++)
        {
            float a = angleOffset + (i * MathF.PI * 2f / sides);
            float px = cx + MathF.Cos(a) * r;
            float py = cy + MathF.Sin(a) * r;
            if (i == 0) _path.MoveTo(px, py);
            else _path.LineTo(px, py);
        }
        _path.Close();
        _fillPaint.Color = fill;
        canvas.DrawPath(_path, _fillPaint);
        _strokePaint.Color = stroke;
        _strokePaint.StrokeWidth = strokeW;
        canvas.DrawPath(_path, _strokePaint);
    }

    public override bool OnTouchEvent(MotionEvent? e)
    {
        if (e == null) return false;

        MotionEventActions action = e.ActionMasked;
        int index = e.ActionIndex;
        int pointerId = e.GetPointerId(index);
        float tx = e.GetX(index);
        float ty = e.GetY(index);

        if (_engine.State == GameState.Start)
        {
            if (action == MotionEventActions.Down)
            {
                for (int i = 0; i < 3; i++)
                {
                    if (_heroCards[i].Contains(tx, ty))
                    {
                        _engine.SelectedHeroType = HeroClassDef.All[i].Type;
                        Invalidate();
                        return true;
                    }
                }
                if (_startBtnRect.Contains(tx, ty))
                {
                    ResetTouchState();
                    _engine.StartNewGame(_engine.SelectedHeroType);
                    return true;
                }
            }
            return true;
        }

        if (_engine.State == GameState.LevelUp)
        {
            if (action == MotionEventActions.Down)
            {
                for (int i = 0; i < _engine.CurrentUpgradeChoices.Count && i < 3; i++)
                {
                    if (_upgradeCards[i].Contains(tx, ty))
                    {
                        ResetTouchState();
                        _engine.SelectUpgrade(i);
                        return true;
                    }
                }
            }
            return true;
        }

        if (_engine.State == GameState.Paused)
        {
            if (action == MotionEventActions.Down)
            {
                if (_resumeBtnRect.Contains(tx, ty))
                {
                    ResetTouchState();
                    _engine.TogglePause();
                }
                else if (_restartBtnRect.Contains(tx, ty))
                {
                    ResetTouchState();
                    _engine.StartNewGame(_engine.SelectedHeroType);
                }
                else if (_heroesBtnRect.Contains(tx, ty))
                {
                    ResetTouchState();
                    _engine.ReturnToStart();
                }
            }
            return true;
        }

        if (_engine.State == GameState.GameOver)
        {
            if (action == MotionEventActions.Down)
            {
                if (_restartBtnRect.Contains(tx, ty))
                {
                    ResetTouchState();
                    _engine.StartNewGame(_engine.SelectedHeroType);
                }
                else if (_heroesBtnRect.Contains(tx, ty))
                {
                    ResetTouchState();
                    _engine.ReturnToStart();
                }
            }
            return true;
        }

        // Playing state multi-touch handling
        switch (action)
        {
            case MotionEventActions.Down:
            case MotionEventActions.PointerDown:
                if (_pauseBtnRect.Contains(tx, ty))
                {
                    ResetTouchState();
                    _engine.TogglePause();
                    return true;
                }
                if (_autoBtnRect.Contains(tx, ty))
                {
                    _engine.AutoFireEnabled = !_engine.AutoFireEnabled;
                    return true;
                }
                if (IsInsideCircle(tx, ty, _dashBtnCx, _dashBtnCy, _dashBtnR * 1.25f))
                {
                    _engine.TriggerDash(_joyVecX, _joyVecY);
                    return true;
                }
                if (IsInsideCircle(tx, ty, _attackBtnCx, _attackBtnCy, _attackBtnR * 1.25f))
                {
                    _attackPointerId = pointerId;
                    _attackHeld = true;
                    return true;
                }
                if (tx < _w * 0.55f && _joyPointerId == -1)
                {
                    _joyPointerId = pointerId;
                    _joyOriginX = tx;
                    _joyOriginY = ty;
                    _joyCurX = tx;
                    _joyCurY = ty;
                    _joyVecX = 0f;
                    _joyVecY = 0f;
                    return true;
                }
                break;

            case MotionEventActions.Move:
                if (_joyPointerId != -1)
                {
                    int joyIdx = e.FindPointerIndex(_joyPointerId);
                    if (joyIdx >= 0)
                    {
                        float jx = e.GetX(joyIdx);
                        float jy = e.GetY(joyIdx);
                        float dx = jx - _joyOriginX;
                        float dy = jy - _joyOriginY;
                        float dist = MathF.Sqrt(dx * dx + dy * dy);
                        if (dist > _joyMaxRadius)
                        {
                            dx = (dx / dist) * _joyMaxRadius;
                            dy = (dy / dist) * _joyMaxRadius;
                        }
                        _joyCurX = _joyOriginX + dx;
                        _joyCurY = _joyOriginY + dy;
                        _joyVecX = dx / _joyMaxRadius;
                        _joyVecY = dy / _joyMaxRadius;
                    }
                }
                break;

            case MotionEventActions.Up:
            case MotionEventActions.PointerUp:
            case MotionEventActions.Cancel:
                if (action == MotionEventActions.Cancel)
                {
                    ResetTouchState();
                    return true;
                }
                if (pointerId == _joyPointerId)
                {
                    _joyPointerId = -1;
                    _joyVecX = 0f;
                    _joyVecY = 0f;
                }
                if (pointerId == _attackPointerId)
                {
                    _attackPointerId = -1;
                    _attackHeld = false;
                }
                break;
        }

        return true;
    }

    private void ResetTouchState()
    {
        _joyPointerId = -1;
        _joyVecX = 0f;
        _joyVecY = 0f;
        _attackPointerId = -1;
        _attackHeld = false;
    }

    private static bool IsInsideCircle(float px, float py, float cx, float cy, float r)
    {
        float dx = px - cx;
        float dy = py - cy;
        return dx * dx + dy * dy <= r * r;
    }
}

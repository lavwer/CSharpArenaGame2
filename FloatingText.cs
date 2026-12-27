using Android.Graphics;

namespace CSharpArenaGame;

public sealed class FloatingText
{
    public string Text = "";
    public float X;
    public float Y;
    public float Vy = -62f;
    public float Life;
    public float MaxLife;
    public float Scale = 1f;
    public Color TextColor;
}

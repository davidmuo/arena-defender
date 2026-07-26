using System;
using System.Collections.Generic;
using ArenaDefender.Core;
using ArenaDefender.Rendering;
using Color = Microsoft.Xna.Framework.Color;

namespace ArenaDefender.Systems;

/// <summary>
/// A lightweight particle engine for all transient visual effects: death bursts,
/// hit sparks, muzzle flashes, pickup rings and floating damage numbers. Every
/// particle animates its size and colour with linear interpolation over its
/// lifetime — the game's densest cluster of Lerp mathematics.
/// </summary>
public sealed class ParticleSystem
{
    private enum Kind { Circle, Glow, Ring, Text }

    private struct Particle
    {
        public Kind Kind;
        public Vector2 Position;
        public Vector2 Velocity;
        public float Life;          // remaining seconds
        public float MaxLife;
        public float StartSize;
        public float EndSize;
        public Color StartColor;
        public Color EndColor;
        public float Drag;          // fraction of velocity lost per second
        public string? Text;
    }

    private const int MaxParticles = 700;
    private readonly List<Particle> _particles = new(MaxParticles);
    private readonly Random _rng = new();

    /// <summary>Removes every live particle, for example when a new run starts.</summary>
    public void Clear() => _particles.Clear();

    /// <summary>Ages every particle, applies drag and movement, and removes expired ones.</summary>
    /// <param name="deltaTime">Elapsed seconds since the previous frame.</param>
    public void Update(float deltaTime)
    {
        for (int i = _particles.Count - 1; i >= 0; i--)
        {
            Particle p = _particles[i];
            p.Life -= deltaTime;
            if (p.Life <= 0f)
            {
                _particles.RemoveAt(i);
                continue;
            }
            p.Velocity *= MathF.Max(0f, 1f - p.Drag * deltaTime);
            p.Position += p.Velocity * deltaTime;
            _particles[i] = p;
        }
    }

    /// <summary>Draws every particle, Lerping size and colour across its lifetime.</summary>
    /// <param name="renderer">Drawing abstraction to render through.</param>
    public void Draw(IRenderer renderer)
    {
        foreach (Particle p in _particles)
        {
            // Lerp: size and colour both slide across the particle's lifetime.
            float t = 1f - p.Life / p.MaxLife;
            float size = MathUtils.Lerp(p.StartSize, p.EndSize, t);
            Color color = ColorUtils.Lerp(p.StartColor, p.EndColor, t);

            switch (p.Kind)
            {
                case Kind.Circle:
                    renderer.FillCircle(p.Position, size, color);
                    break;
                case Kind.Glow:
                    renderer.DrawGlow(p.Position, size, color);
                    break;
                case Kind.Ring:
                    renderer.DrawCircleOutline(p.Position, size, 2.5f, color);
                    break;
                case Kind.Text:
                    float textScale = MathUtils.Lerp(1.05f, 0.75f, t) * size;   // size doubles as font scale
                    renderer.DrawTextCentered(p.Text ?? "", p.Position, color, FontSize.Normal, textScale);
                    break;
            }
        }
    }

    private void Add(in Particle particle)
    {
        if (_particles.Count >= MaxParticles) _particles.RemoveAt(0); // recycle oldest
        _particles.Add(particle);
    }

    private float Rand(float min, float max) => MathUtils.Lerp(min, max, (float)_rng.NextDouble());

    private Vector2 RandDirection() => Vector2.FromAngle(Rand(0f, MathF.Tau));

    // ---- Emitters ------------------------------------------------------------

    /// <summary>Explosion when an enemy dies: debris burst + glow flash + expanding ring.</summary>
    public void EmitDeathBurst(Vector2 position, Color color, float scale = 1f)
    {
        int count = (int)(14 * scale);
        for (int i = 0; i < count; i++)
        {
            Add(new Particle
            {
                Kind = Kind.Circle,
                Position = position,
                Velocity = RandDirection() * Rand(60f, 260f) * scale,
                MaxLife = Rand(0.25f, 0.6f),
                Life = 0.6f,
                StartSize = Rand(2.5f, 5.5f) * scale,
                EndSize = 0.5f,
                StartColor = color,
                EndColor = ColorUtils.WithAlpha(color, 0f),
                Drag = 3.5f,
            });
        }
        // Bright core flash.
        Add(new Particle
        {
            Kind = Kind.Glow, Position = position, Velocity = Vector2.Zero,
            MaxLife = 0.22f, Life = 0.22f,
            StartSize = 34f * scale, EndSize = 6f,
            StartColor = ColorUtils.WithAlpha(Color.White, 0.9f), EndColor = ColorUtils.WithAlpha(color, 0f),
        });
        // Expanding shockwave ring.
        Add(new Particle
        {
            Kind = Kind.Ring, Position = position, Velocity = Vector2.Zero,
            MaxLife = 0.3f, Life = 0.3f,
            StartSize = 8f * scale, EndSize = 42f * scale,
            StartColor = ColorUtils.WithAlpha(color, 0.8f), EndColor = ColorUtils.WithAlpha(color, 0f),
        });
    }

    /// <summary>Small sparks where a projectile strikes something.</summary>
    public void EmitHitSparks(Vector2 position, Vector2 incomingDirection, Color color)
    {
        for (int i = 0; i < 5; i++)
        {
            // Sparks bounce roughly back along the reversed shot direction.
            Vector2 dir = (-incomingDirection + RandDirection() * 0.7f).Normalized();
            Add(new Particle
            {
                Kind = Kind.Circle,
                Position = position,
                Velocity = dir * Rand(90f, 220f),
                MaxLife = Rand(0.12f, 0.3f),
                Life = 0.3f,
                StartSize = Rand(1.5f, 3.2f),
                EndSize = 0.4f,
                StartColor = Color.White,
                EndColor = ColorUtils.WithAlpha(color, 0f),
                Drag = 4f,
            });
        }
    }

    /// <summary>Quick flash at the muzzle when the player fires.</summary>
    public void EmitMuzzleFlash(Vector2 position, Vector2 direction)
    {
        Add(new Particle
        {
            Kind = Kind.Glow, Position = position + direction * 4f, Velocity = direction * 40f,
            MaxLife = 0.08f, Life = 0.08f,
            StartSize = 15f, EndSize = 3f,
            StartColor = ColorUtils.WithAlpha(new Color(255, 240, 180), 0.95f),
            EndColor = ColorUtils.WithAlpha(new Color(255, 180, 80), 0f),
        });
    }

    /// <summary>Celebration ring + sparkles when a power-up is collected.</summary>
    public void EmitPickupBurst(Vector2 position, Color color)
    {
        Add(new Particle
        {
            Kind = Kind.Ring, Position = position, Velocity = Vector2.Zero,
            MaxLife = 0.35f, Life = 0.35f,
            StartSize = 10f, EndSize = 52f,
            StartColor = ColorUtils.WithAlpha(color, 0.9f), EndColor = ColorUtils.WithAlpha(color, 0f),
        });
        for (int i = 0; i < 10; i++)
        {
            Add(new Particle
            {
                Kind = Kind.Circle, Position = position,
                Velocity = RandDirection() * Rand(40f, 150f),
                MaxLife = Rand(0.3f, 0.55f), Life = 0.55f,
                StartSize = Rand(2f, 4f), EndSize = 0.5f,
                StartColor = Color.White, EndColor = ColorUtils.WithAlpha(color, 0f),
                Drag = 2.5f,
            });
        }
    }

    /// <summary>Floating combat number that rises and fades; crits pass a larger scale.</summary>
    public void EmitDamageNumber(Vector2 position, float amount, Color color, float scale = 1f)
    {
        Add(new Particle
        {
            Kind = Kind.Text,
            Text = ((int)MathF.Round(amount)).ToString(),
            Position = position + new Vector2(Rand(-8f, 8f), -6f),
            Velocity = new Vector2(Rand(-14f, 14f), -70f),
            MaxLife = 0.7f, Life = 0.7f,
            StartSize = scale, EndSize = scale,   // text kind uses size as its font scale
            StartColor = color, EndColor = ColorUtils.WithAlpha(color, 0f),
            Drag = 1.2f,
        });
    }

    /// <summary>Short-lived trail puff (used behind the player during speed boost / dashes).</summary>
    public void EmitTrail(Vector2 position, Color color)
    {
        Add(new Particle
        {
            Kind = Kind.Circle, Position = position, Velocity = Vector2.Zero,
            MaxLife = 0.3f, Life = 0.3f,
            StartSize = 7f, EndSize = 1f,
            StartColor = ColorUtils.WithAlpha(color, 0.4f), EndColor = ColorUtils.WithAlpha(color, 0f),
        });
    }
}

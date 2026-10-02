using System;

namespace TankArena.Presentation;

public enum CombatToneKind { Fire, Ricochet, ProtectedHit, Destruction, Respawn }

/// <summary>Deterministic, original short PCM cues; no imported audio material.</summary>
public static class CombatToneSynthesis
{
    public const int SampleRate = 22050;

    public static byte[] Build(CombatToneKind kind)
    {
        float duration = kind switch
        {
            CombatToneKind.Fire => 0.09f,
            CombatToneKind.Ricochet => 0.10f,
            CombatToneKind.ProtectedHit => 0.14f,
            CombatToneKind.Destruction => 0.23f,
            _ => 0.18f
        };
        int count = (int)(SampleRate * duration);
        byte[] data = new byte[count * 2];
        double phase = 0;
        for (int index = 0; index < count; index++)
        {
            double progress = (double)index / count;
            double frequency = kind switch
            {
                CombatToneKind.Fire => 590 - 310 * progress,
                CombatToneKind.Ricochet => 760 + 670 * progress,
                CombatToneKind.ProtectedHit => 410 - 170 * progress,
                CombatToneKind.Destruction => 165 - 105 * progress,
                _ => 320 + 390 * progress
            };
            phase += 2 * Math.PI * frequency / SampleRate;
            double wave = Math.Sin(phase);
            if (kind == CombatToneKind.Ricochet || kind == CombatToneKind.Respawn)
                wave = 0.76 * wave + 0.24 * Math.Sin(phase * 1.5);
            if (kind == CombatToneKind.Destruction)
            {
                uint noise = unchecked((uint)index * 1664525u + 1013904223u);
                wave = 0.58 * wave + 0.42 * ((noise >> 16) / 32767.5 - 1);
            }
            if (kind == CombatToneKind.ProtectedHit)
                wave *= 0.55 + 0.45 * Math.Cos(progress * Math.PI * 5);
            double attack = Math.Min(1, index / (SampleRate * 0.005));
            double envelope = attack * Math.Pow(1 - progress, 2);
            short sample = (short)Math.Clamp(wave * envelope * 17000, short.MinValue, short.MaxValue);
            data[index * 2] = (byte)sample;
            data[index * 2 + 1] = (byte)(sample >> 8);
        }
        return data;
    }
}

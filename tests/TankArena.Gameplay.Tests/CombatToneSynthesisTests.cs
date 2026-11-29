using System;
using TankArena.Presentation;

namespace TankArena.Gameplay.Tests;

internal static class CombatToneSynthesisTests
{
    public static void Run()
    {
        foreach (CombatToneKind kind in Enum.GetValues<CombatToneKind>())
        {
            byte[] pcm = CombatToneSynthesis.Build(kind);
            if (pcm.Length < CombatToneSynthesis.SampleRate / 10 || pcm.Length > CombatToneSynthesis.SampleRate / 2
                || pcm.Length % 2 != 0)
                throw new InvalidOperationException($"{kind} has an invalid PCM duration");
            int peak = 0;
            for (int i = 0; i < pcm.Length; i += 2)
                peak = Math.Max(peak, Math.Abs((int)(short)(pcm[i] | pcm[i + 1] << 8)));
            if (peak < 1000 || peak >= short.MaxValue)
                throw new InvalidOperationException($"{kind} is silent or clipping");
            int last = pcm.Length - 2;
            if (Math.Abs((int)(short)(pcm[last] | pcm[last + 1] << 8)) > 100)
                throw new InvalidOperationException($"{kind} does not fade out");
        }
        if (CombatToneSynthesis.Build(CombatToneKind.Fire).AsSpan().SequenceEqual(
            CombatToneSynthesis.Build(CombatToneKind.Ricochet)))
            throw new InvalidOperationException("Fire and ricochet should be distinct");
    }
}

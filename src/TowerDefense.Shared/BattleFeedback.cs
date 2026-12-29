using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Audio;
using Microsoft.Xna.Framework.Input;

namespace TowerDefense;

public enum BattleSound { Arrow, Cannon, Frost, Hit, Goal }

public sealed class BattleFeedback : IDisposable
{
    const int SampleRate = 22050;
    readonly GamePreferences _preferences;
    readonly Action<int, int> _vibrate;
    readonly SoundEffect[] _sounds = new SoundEffect[5];
    readonly float[] _soundCooldowns = new float[5];
    readonly bool[] _queued = new bool[5];
    bool _audioUnavailable;
    float _vibrationCooldown, _controllerTime;

    public BattleFeedback(GamePreferences preferences, Action<int, int> vibrate)
    {
        _preferences = preferences;
        _vibrate = vibrate;
    }

    public void Queue(BattleSound sound) => _queued[(int)sound] = true;

    public void Update(float dt, bool active)
    {
        for (int i = 0; i < _soundCooldowns.Length; i++)
            _soundCooldowns[i] = Math.Max(0, _soundCooldowns[i] - dt);
        _vibrationCooldown = Math.Max(0, _vibrationCooldown - dt);
        if (_controllerTime > 0)
        {
            _controllerTime -= dt;
            if (_controllerTime <= 0 || !active || !_preferences.VibrationEnabled)
            {
                GamePad.SetVibration(PlayerIndex.One, 0, 0);
                _controllerTime = 0;
            }
        }
    }

    public void PlayQueued(bool active)
    {
        BattleSound? strongest = null;
        for (int i = 0; i < _queued.Length; i++)
        {
            if (!_queued[i]) continue;
            _queued[i] = false;
            if (!active) continue;

            var sound = (BattleSound)i;
            if (_preferences.SoundEnabled && !_audioUnavailable && _soundCooldowns[i] <= 0)
            {
                try
                {
                    _sounds[i] ??= CreateSound(sound);
                    _sounds[i].Play();
                    _soundCooldowns[i] = 0.1f;
                }
                catch (NoAudioHardwareException ex)
                {
                    _audioUnavailable = true;
                    Console.Error.WriteLine($"Audio unavailable: {ex.Message}");
                }
            }
            if (strongest == null || Strength(sound) > Strength(strongest.Value))
                strongest = sound;
        }

        if (strongest == null || !_preferences.VibrationEnabled || _vibrationCooldown > 0) return;
        int amplitude = Strength(strongest.Value);
        int duration = strongest.Value == BattleSound.Goal ? 100 : strongest.Value == BattleSound.Cannon ? 75 : 35;
        if (_vibrate != null) _vibrate(duration, amplitude);
        else
        {
            float strength = amplitude / 255f;
            GamePad.SetVibration(PlayerIndex.One, strength, strength);
            _controllerTime = duration / 1000f;
        }
        _vibrationCooldown = 0.18f;
    }

    static int Strength(BattleSound sound) => sound switch
    {
        BattleSound.Arrow => 65,
        BattleSound.Frost => 80,
        BattleSound.Hit => 100,
        BattleSound.Cannon => 180,
        BattleSound.Goal => 230,
        _ => throw new ArgumentOutOfRangeException(nameof(sound)),
    };

    static SoundEffect CreateSound(BattleSound sound)
    {
        float duration = sound switch
        {
            BattleSound.Arrow => 0.11f,
            BattleSound.Cannon => 0.24f,
            BattleSound.Frost => 0.19f,
            BattleSound.Hit => 0.08f,
            BattleSound.Goal => 0.27f,
            _ => throw new ArgumentOutOfRangeException(nameof(sound)),
        };
        int samples = (int)(SampleRate * duration);
        byte[] pcm = new byte[samples * 2];
        var noise = new Random(100 + (int)sound);
        double phase = 0;
        for (int i = 0; i < samples; i++)
        {
            double t = i / (double)samples;
            double frequency = sound switch
            {
                BattleSound.Arrow => 1000 - 650 * t,
                BattleSound.Cannon => 115 - 70 * t,
                BattleSound.Frost => 700 + 900 * t,
                BattleSound.Hit => 260 - 120 * t,
                BattleSound.Goal => 220 - 140 * t,
                _ => throw new ArgumentOutOfRangeException(nameof(sound)),
            };
            phase += 2 * Math.PI * frequency / SampleRate;
            double tone = Math.Sin(phase);
            double hiss = noise.NextDouble() * 2 - 1;
            double mix = sound switch
            {
                BattleSound.Arrow => 0.3 * tone + 0.7 * hiss,
                BattleSound.Cannon => 0.55 * tone + 0.45 * hiss,
                BattleSound.Frost => 0.75 * tone + 0.25 * hiss,
                BattleSound.Hit => 0.3 * tone + 0.7 * hiss,
                BattleSound.Goal => 0.8 * tone + 0.2 * hiss,
                _ => throw new ArgumentOutOfRangeException(nameof(sound)),
            };
            double envelope = Math.Min(1, t * 80) * Math.Pow(1 - t, 2);
            short sample = (short)(mix * envelope * short.MaxValue * 0.35);
            pcm[i * 2] = (byte)sample;
            pcm[i * 2 + 1] = (byte)(sample >> 8);
        }
        return new SoundEffect(pcm, SampleRate, AudioChannels.Mono);
    }

    public void Dispose()
    {
        if (_controllerTime > 0) GamePad.SetVibration(PlayerIndex.One, 0, 0);
        foreach (var sound in _sounds) sound?.Dispose();
    }
}

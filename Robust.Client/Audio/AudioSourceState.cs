using System.Numerics;

namespace Robust.Client.Audio;

/// <summary>
/// An audio source's values as OpenAL has them (read back), for tests.
/// </summary>
public readonly record struct AudioSourceState(
    bool Relative,
    Vector3 Position,
    float Gain,
    float Pitch,
    float ReferenceDistance,
    float RolloffFactor,
    float MaxDistance,
    bool Looping,
    bool Playing,
    float Occlusion,
    int AuxiliarySlot,
    float SendGain,
    float SendGainHF,
    int Channels,
    int Spatialize);

/// <summary>
/// The listener and device values as OpenAL has them, for tests.
/// </summary>
public readonly record struct AudioListenerState(
    Vector3 Position,
    bool Hrtf,
    int DistanceModel,
    float DopplerFactor,
    bool Efx);

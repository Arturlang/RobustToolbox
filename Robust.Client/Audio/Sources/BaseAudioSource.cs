using System;
using System.Numerics;
using OpenTK.Audio.OpenAL;
using Robust.Client.Audio.Effects;
using Robust.Shared.Audio.Effects;
using Robust.Shared.Audio.Sources;
using Robust.Shared.Audio.Systems;
using Robust.Shared.Maths;

namespace Robust.Client.Audio.Sources;

public abstract class BaseAudioSource : IAudioSource
{
    /*
     * This may look weird having all these methods here however
     * we need to handle disposing plus checking for errors hence we get this.
     */

    /// <summary>
    /// Handle to the AL source.
    /// </summary>
    protected int SourceHandle;

    /// <summary>
    /// Source to the EFX filter if applicable.
    /// </summary>
    protected int FilterHandle;

    /// <summary>
    /// EFX filter on the auxiliary send, if the send is not at full gain.
    /// </summary>
    protected int SendFilterHandle;

    private int _sendSlot;
    private float _sendGain = 1f, _sendGainHF = 1f;

    internal readonly AudioManager Master;

    /// <summary>
    /// Prior gain that was set.
    /// </summary>
    private float _gain;

    private float _occlusion;

    private bool IsEfxSupported => Master.IsEfxSupported;

    internal BaseAudioSource(AudioManager master, int sourceHandle)
    {
        Master = master;
        SourceHandle = sourceHandle;
        AL.GetSource(SourceHandle, ALSourcef.Gain, out _gain);
    }

    /// <inheritdoc />
    public void Pause()
    {
        AL.SourcePause(SourceHandle);
    }

    /// <inheritdoc />
    public void StartPlaying()
    {
        if (Playing)
            return;

        Playing = true;
    }

    /// <inheritdoc />
    public void StopPlaying()
    {
        if (!Playing)
            return;

        Playing = false;
    }

    /// <inheritdoc />
    public void Restart()
    {
        AL.SourceRewind(SourceHandle);
        StartPlaying();
    }

    /// <inheritdoc />
    public virtual bool Playing
    {
        get
        {
            _checkDisposed();
            var state = AL.GetSource(SourceHandle, ALGetSourcei.SourceState);
            Master._checkAlError();
            return state == (int)ALSourceState.Playing;
        }
        set
        {
            _checkDisposed();

            if (value)
            {
                AL.SourcePlay(SourceHandle);
            }
            else
            {
                AL.SourceStop(SourceHandle);
            }


            Master._checkAlError();
        }
    }

    /// <inheritdoc />
    public bool Looping
    {
        get
        {
            _checkDisposed();
            AL.GetSource(SourceHandle, ALSourceb.Looping, out var ret);
            Master._checkAlError();
            return ret;
        }
        set
        {
            _checkDisposed();
            AL.Source(SourceHandle, ALSourceb.Looping, value);
            Master._checkAlError();
        }
    }

    /// <inheritdoc />
    public bool Global
    {
        get
        {
            _checkDisposed();
            AL.GetSource(SourceHandle, ALSourceb.SourceRelative, out var value);
            Master._checkAlError();
            return value;
        }
        set
        {
            _checkDisposed();
            AL.Source(SourceHandle, ALSourceb.SourceRelative, value);
            Master._checkAlError();
        }
    }

    /// <inheritdoc />
    public virtual Vector2 Position
    {
        get
        {
            _checkDisposed();
            AL.GetSource(SourceHandle, ALSource3f.Position, out var x, out var y, out _);
            Master._checkAlError();
            return new Vector2(x, y);
        }
        set
        {
            _checkDisposed();

            var (x, y) = value;

            if (!AreFinite(x, y))
            {
                return;
            }

            AL.Source(SourceHandle, ALSource3f.Position, x, y, 0);
            Master._checkAlError();
        }
    }

    /// <inheritdoc />
    public float Pitch
    {
        get
        {
            _checkDisposed();
            AL.GetSource(SourceHandle, ALSourcef.Pitch, out var value);
            Master._checkAlError();
            return value;
        }
        set
        {
            _checkDisposed();
            AL.Source(SourceHandle, ALSourcef.Pitch, value);
            Master._checkAlError();
        }
    }

    /// <inheritdoc />
    public float Volume
    {
        get
        {
            var gain = Gain;
            var volume = SharedAudioSystem.GainToVolume(gain);
            return volume;
        }
        set => Gain = SharedAudioSystem.VolumeToGain(value);
    }

    /// <inheritdoc />
    public float Gain
    {
        get
        {
            _checkDisposed();
            AL.GetSource(SourceHandle, ALSourcef.Gain, out var gain);
            Master._checkAlError();
            return gain;
        }
        set
        {
            if (float.IsNaN(value))
            {
                Master.LogError($"Tried to set NaN gain, setting audio source to 0f: {Environment.StackTrace}");
                value = 0f;
            }

            _checkDisposed();
            var priorOcclusion = 1f;
            if (!IsEfxSupported)
            {
                AL.GetSource(SourceHandle, ALSourcef.Gain, out var priorGain);
                // Default to 0 to avoid spiking audio, just means it will be muted for a frame in this case.
                priorOcclusion = _gain == 0 ? 1f : priorGain / _gain;
            }

            _gain = value;
            AL.Source(SourceHandle, ALSourcef.Gain, _gain * priorOcclusion);
            Master.LogALError($"Gain is {_gain:0.00} and priorOcclusion is {priorOcclusion:0.00}. EFX supported: {IsEfxSupported}");
        }
    }

    /// <inheritdoc />
    public float MaxDistance
    {
        get
        {
            _checkDisposed();
            AL.GetSource(SourceHandle, ALSourcef.MaxDistance, out var value);
            Master._checkAlError();
            return value;
        }
        set
        {
            _checkDisposed();
            AL.Source(SourceHandle, ALSourcef.MaxDistance, value);
            Master.LogALError($"MaxDistance is {value:0.00}");
        }
    }

    /// <inheritdoc />
    public float RolloffFactor
    {
        get
        {
            _checkDisposed();
            AL.GetSource(SourceHandle, ALSourcef.RolloffFactor, out var value);
            Master._checkAlError();
            return value;
        }
        set
        {
            _checkDisposed();
            AL.Source(SourceHandle, ALSourcef.RolloffFactor, value);
            Master.LogALError($"RolloffFactor is {value:0.00}");
        }
    }

    /// <inheritdoc />
    public float ReferenceDistance
    {
        get
        {
            _checkDisposed();
            AL.GetSource(SourceHandle, ALSourcef.ReferenceDistance, out var value);
            Master._checkAlError();
            return value;
        }
        set
        {
            _checkDisposed();
            AL.Source(SourceHandle, ALSourcef.ReferenceDistance, value);
            Master.LogALError($"ReferenceDistance is {value:0.00}");
        }
    }

    /// <inheritdoc />
    public float Occlusion
    {
        get => _occlusion;
        set
        {
            _checkDisposed();
            var cutoff = MathF.Exp(-value * 1);
            var gain = MathF.Pow(cutoff, 0.1f);
            if (IsEfxSupported)
            {
                SetOcclusionEfx(gain, cutoff);
            }
            else
            {
                gain *= gain * gain;
                AL.Source(SourceHandle, ALSourcef.Gain, _gain * gain);
            }

            _occlusion = value;
            Master._checkAlError();
        }
    }

    /// <inheritdoc />
    public float PlaybackPosition
    {
        get
        {
            _checkDisposed();
            AL.GetSource(SourceHandle, ALSourcef.SecOffset, out var value);
            Master._checkAlError();
            return value;
        }
        set
        {
            _checkDisposed();

            value = MathF.Max(value, 0f);
            AL.Source(SourceHandle, ALSourcef.SecOffset, value);
            Master._checkAlError($"Tried to set invalid playback position of {value:0.00}");
        }
    }

    /// <inheritdoc />
    public Vector2 Velocity
    {
        get
        {
            _checkDisposed();

            AL.GetSource(SourceHandle, ALSource3f.Velocity, out var x, out var y, out _);
            Master._checkAlError();
            return new Vector2(x, y);
        }
        set
        {
            _checkDisposed();

            var (x, y) = value;

            if (!AreFinite(x, y))
            {
                return;
            }

            AL.Source(SourceHandle, ALSource3f.Velocity, x, y, 0);
            Master._checkAlError();
        }
    }

    void IAudioSource.SetAuxiliary(IAuxiliaryAudio? audio)
    {
        _checkDisposed();
        if (!IsEfxSupported)
            return;

        if (audio is AuxiliaryAudio impAudio)
        {
            ALC.EFX.Source(SourceHandle, EFXSourceInteger3.AuxiliarySendFilter, impAudio.Handle, 0, 0);
            _sendSlot = impAudio.Handle;
        }
        else
        {
            ALC.EFX.Source(SourceHandle, EFXSourceInteger3.AuxiliarySendFilter, 0, 0, 0);
            _sendSlot = 0;
        }

        _sendGain = _sendGainHF = 1f;
        Master._checkAlError();
    }

    /// <summary>
    /// Sends the source to an auxiliary slot at a gain (0 to 1) and a high-frequency gain. Gain 0 or no slot: no send.
    /// </summary>
    public void SetAuxiliarySend(IAuxiliaryAudio? audio, float gain, float gainHF)
    {
        _checkDisposed();
        if (!IsEfxSupported)
            return;

        gain = Math.Clamp(gain, 0f, 1f);
        gainHF = Math.Clamp(gainHF, 0f, 1f);
        if (audio is not AuxiliaryAudio impAudio || gain <= 0f)
        {
            ALC.EFX.Source(SourceHandle, EFXSourceInteger3.AuxiliarySendFilter, 0, 0, 0);
            _sendSlot = 0;
            _sendGain = 0f;
            _sendGainHF = 0f;
            Master._checkAlError();
            return;
        }

        var filter = 0;
        if (gain < 1f || gainHF < 1f)
        {
            if (SendFilterHandle == 0)
            {
                SendFilterHandle = ALC.EFX.GenFilter();
                ALC.EFX.Filter(SendFilterHandle, FilterInteger.FilterType, (int) FilterType.Lowpass);
            }

            ALC.EFX.Filter(SendFilterHandle, FilterFloat.LowpassGain, gain);
            ALC.EFX.Filter(SendFilterHandle, FilterFloat.LowpassGainHF, gainHF);
            filter = SendFilterHandle;
        }

        ALC.EFX.Source(SourceHandle, EFXSourceInteger3.AuxiliarySendFilter, impAudio.Handle, 0, filter);
        _sendSlot = impAudio.Handle;
        _sendGain = gain;
        _sendGainHF = gainHF;
        Master._checkAlError();
    }

    /// <summary>
    /// Sets the position in 3D. Relative: from the listener, on the listener's axes (x right, y up, z back).
    /// </summary>
    public void SetPosition3D(Vector3 position, bool relative)
    {
        _checkDisposed();
        if (!float.IsFinite(position.X) || !float.IsFinite(position.Y) || !float.IsFinite(position.Z))
            return;

        AL.Source(SourceHandle, ALSourceb.SourceRelative, relative);
        AL.Source(SourceHandle, ALSource3f.Position, position.X, position.Y, position.Z);
        Master._checkAlError();
    }

    // AL_SOFT_source_spatialize
    private const int AlSourceSpatializeSoft = 0x1214;

    /// <summary>
    /// Spatialize: a stereo (multichannel) buffer is mixed to mono and placed like a mono one. OpenAL's default
    /// plays a multichannel buffer as it is, with no position or distance gain. Needs AL_SOFT_source_spatialize.
    /// </summary>
    public void SetSpatialize(bool spatialize)
    {
        _checkDisposed();
        if (!Master.HasSourceSpatialize)
            return;

        // AL_FALSE, AL_TRUE; the default is AL_AUTO (2): mono only
        AL.Source(SourceHandle, (ALSourcei) AlSourceSpatializeSoft, spatialize ? 1 : 2);
        Master._checkAlError();
    }

    /// <summary>
    /// The source's values as OpenAL has them, for tests.
    /// </summary>
    public AudioSourceState GetState()
    {
        _checkDisposed();
        var spatialize = 2;
        if (Master.HasSourceSpatialize)
            AL.GetSource(SourceHandle, (ALGetSourcei) AlSourceSpatializeSoft, out spatialize);
        AL.GetSource(SourceHandle, ALGetSourcei.Buffer, out var buffer);
        var channels = 0;
        if (buffer != 0)
            AL.GetBuffer(buffer, ALGetBufferi.Channels, out channels);
        AL.GetSource(SourceHandle, ALSourceb.SourceRelative, out var relative);
        AL.GetSource(SourceHandle, ALSource3f.Position, out var x, out var y, out var z);
        AL.GetSource(SourceHandle, ALSourcef.Gain, out var gain);
        AL.GetSource(SourceHandle, ALSourcef.Pitch, out var pitch);
        AL.GetSource(SourceHandle, ALSourcef.ReferenceDistance, out var refDistance);
        AL.GetSource(SourceHandle, ALSourcef.RolloffFactor, out var rolloff);
        AL.GetSource(SourceHandle, ALSourcef.MaxDistance, out var maxDistance);
        AL.GetSource(SourceHandle, ALSourceb.Looping, out var looping);
        var state = AL.GetSource(SourceHandle, ALGetSourcei.SourceState);
        Master._checkAlError();
        return new AudioSourceState(relative, new Vector3(x, y, z), gain, pitch, refDistance, rolloff, maxDistance,
            looping, state == (int) ALSourceState.Playing, _occlusion, _sendSlot, _sendSlot == 0 ? 0f : _sendGain,
            _sendSlot == 0 ? 0f : _sendGainHF, channels, spatialize);
    }

    /// <summary>
    /// Deletes the send filter; off the main thread it is queued.
    /// </summary>
    protected void DeleteSendFilter(bool mainThread)
    {
        if (SendFilterHandle == 0)
            return;

        if (mainThread)
            ALC.EFX.DeleteFilter(SendFilterHandle);
        else
            Master.DeleteFilterOnMainThread(SendFilterHandle);

        SendFilterHandle = 0;
    }

    private void SetOcclusionEfx(float gain, float cutoff)
    {
        if (FilterHandle == 0)
        {
            FilterHandle = ALC.EFX.GenFilter();
            ALC.EFX.Filter(FilterHandle, FilterInteger.FilterType, (int) FilterType.Lowpass);
        }

        ALC.EFX.Filter(FilterHandle, FilterFloat.LowpassGain, gain);
        ALC.EFX.Filter(FilterHandle, FilterFloat.LowpassGainHF, cutoff);
        AL.Source(SourceHandle, ALSourcei.EfxDirectFilter, FilterHandle);
    }

    protected static bool AreFinite(float x, float y)
    {
        if (float.IsFinite(x) && float.IsFinite(y))
        {
            return true;
        }

        return false;
    }

    ~BaseAudioSource()
    {
        Dispose(false);
    }

    public void Dispose()
    {
        Dispose(true);
        GC.SuppressFinalize(this);
    }

    protected abstract void Dispose(bool disposing);

    protected bool _isDisposed()
    {
        return SourceHandle == -1;
    }

    protected void _checkDisposed()
    {
        if (SourceHandle == -1)
        {
            throw new ObjectDisposedException(nameof(BaseAudioSource));
        }
    }
}

using Robust.Client.Audio.Effects;
using Robust.Shared.Audio.Components;
using Robust.Shared.GameObjects;

namespace Robust.Client.Audio;

public sealed partial class AudioSystem
{
    protected override void InitializeEffect()
    {
        base.InitializeEffect();
        SubscribeLocalEvent<AudioEffectComponent, ComponentAdd>(OnEffectAdd);
        SubscribeLocalEvent<AudioEffectComponent, ComponentShutdown>(OnEffectShutdown);

        SubscribeLocalEvent<AudioAuxiliaryComponent, ComponentAdd>(OnAuxiliaryAdd);
        SubscribeLocalEvent<AudioAuxiliaryComponent, AfterAutoHandleStateEvent>(OnAuxiliaryAuto);
    }

    private void OnEffectAdd(EntityUid uid, AudioEffectComponent component, ComponentAdd args)
    {
        var effect = new AudioEffect(_audio);
        component.Effect = effect;
    }

    private void OnEffectShutdown(EntityUid uid, AudioEffectComponent component, ComponentShutdown args)
    {
        if (component.Effect is AudioEffect effect)
        {
            effect.Dispose();
        }
    }

    private void OnAuxiliaryAdd(EntityUid uid, AudioAuxiliaryComponent component, ComponentAdd args)
    {
        component.Auxiliary = new AuxiliaryAudio();
    }

    private void OnAuxiliaryAuto(EntityUid uid, AudioAuxiliaryComponent component, ref AfterAutoHandleStateEvent args)
    {
        if (TryComp<AudioEffectComponent>(component.Effect, out var effectComp))
        {
            component.Auxiliary.SetEffect(effectComp.Effect);
        }
        else
        {
            component.Auxiliary.SetEffect(null);
        }
    }

    public override void SetAuxiliary(EntityUid uid, AudioComponent audio, EntityUid? auxUid)
    {
        base.SetAuxiliary(uid, audio, auxUid);
        if (TryComp<AudioAuxiliaryComponent>(audio.Auxiliary, out var auxComp))
        {
            audio.Source.SetAuxiliary(auxComp.Auxiliary);
        }
        else
        {
            audio.Source.SetAuxiliary(null);
        }
    }

    /// <summary>
    /// As <see cref="SetAuxiliary"/>, with the send at a gain (0 to 1) and a high-frequency gain. Gain 0: no send.
    /// </summary>
    public void SetAuxiliarySend(EntityUid uid, AudioComponent audio, EntityUid? auxUid, float gain, float gainHF)
    {
        if (gain <= 0f)
            auxUid = null;

        base.SetAuxiliary(uid, audio, auxUid);
        if (audio.Source is not Sources.BaseAudioSource source)
            return;

        source.SetAuxiliarySend(TryComp<AudioAuxiliaryComponent>(auxUid, out var auxComp) ? auxComp.Auxiliary : null,
            gain, gainHF);
    }

    /// <summary>
    /// Places a source in 3D. Relative: from the listener, on the listener's axes (x right, y up, z back), and
    /// not moved by the system; it must be a global source (see PlayGlobal), as only those keep their position.
    /// </summary>
    public void SetPosition3D(AudioComponent audio, System.Numerics.Vector3 position, bool relative)
    {
        if (audio.Source is Sources.BaseAudioSource source)
            source.SetPosition3D(position, relative);
    }

    /// <summary>Playback speed of a source (1 is the file's own rate)</summary>
    public void SetPitch(AudioComponent audio, float pitch)
    {
        audio.Pitch = pitch;
    }

    public void SetLooping(AudioComponent audio, bool looping)
    {
        audio.Looping = looping;
    }

    /// <summary>The distance to which a source plays at full volume, and (if given) the distance where it ends</summary>
    public void SetDistances(AudioComponent audio, float reference, float? max = null)
    {
        audio.ReferenceDistance = reference;
        if (max != null)
            audio.MaxDistance = max.Value;
    }

    /// <summary>
    /// Spatialize a multichannel (stereo) source: mixed to mono and placed, with distance gain. Off: OpenAL's
    /// default, a stereo buffer plays as it is (no position, no distance gain).
    /// </summary>
    public void SetSpatialize(AudioComponent audio, bool spatialize)
    {
        if (audio.Source is Sources.BaseAudioSource source)
            source.SetSpatialize(spatialize);
    }

    /// <summary>
    /// A source's values as OpenAL has them, for tests; null for a source with no OpenAL source.
    /// </summary>
    public AudioSourceState? GetSourceState(AudioComponent audio)
    {
        return audio.Source is Sources.BaseAudioSource source ? source.GetState() : null;
    }

    /// <summary>
    /// The listener and device values as OpenAL has them, for tests.
    /// </summary>
    public AudioListenerState GetListenerState() => _audio.GetListenerState();

    public override void SetEffect(EntityUid auxUid, AudioAuxiliaryComponent aux, EntityUid? effectUid)
    {
        base.SetEffect(auxUid, aux, effectUid);
        if (TryComp<AudioEffectComponent>(aux.Effect, out var effectComp))
        {
            aux.Auxiliary.SetEffect(effectComp.Effect);
        }
        else
        {
            aux.Auxiliary.SetEffect(null);
        }
    }
}

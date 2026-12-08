using System.Collections.Generic;
using UnityEngine;

internal sealed class ChasquiFeedback : MonoBehaviour
{
    internal enum Cue { Moneda, Racion, LanzaRoca, LanzaTela, Quipu, AvisoVigia, AvisoHondero, AvisoCentinela, Entrega, GolpeChasqui }

    struct Coin
    {
        internal Transform Art;
        internal Vector3 Start, Scale;
        internal float CollectedAt;
    }

    readonly List<Coin> coins = new List<Coin>();
    readonly Dictionary<Cue, AudioClip> clips = new Dictionary<Cue, AudioClip>();
    Transform player;
    AudioSource effects, cues, ambience;
    float nextCoin, nextHit;
    float ambientLevel = .58f;

    internal void Configure(Transform target)
    {
        player = target;
        effects = gameObject.AddComponent<AudioSource>();
        effects.playOnAwake = false;
        cues = gameObject.AddComponent<AudioSource>();
        cues.playOnAwake = false;
        ambience = gameObject.AddComponent<AudioSource>();
        ambience.playOnAwake = false;
        ambience.clip = Resources.Load<AudioClip>("ChasquiAudio/VientoYHojas");
        ambience.loop = true;
        ambience.volume = ambientLevel;
        if (ambience.clip != null) ambience.Play();

        foreach (Cue cue in System.Enum.GetValues(typeof(Cue)))
            clips[cue] = Resources.Load<AudioClip>("ChasquiAudio/" + cue);
    }

    internal void SetAmbience(bool exploring, bool finished)
    {
        ambientLevel = finished ? 0 : exploring ? .58f : .17f;
    }

    internal void Play(Cue cue)
    {
        if (!clips.TryGetValue(cue, out AudioClip clip) || clip == null) return;
        float now = Time.unscaledTime;
        switch (cue)
        {
            case Cue.Moneda:
                if (now < nextCoin) return;
                nextCoin = now + .20f;
                effects.PlayOneShot(clip, .43f);
                break;
            case Cue.LanzaRoca:
            case Cue.LanzaTela:
                if (now < nextHit) return;
                nextHit = now + .075f;
                effects.PlayOneShot(clip, .54f);
                break;
            case Cue.AvisoCentinela:
            case Cue.AvisoHondero:
            case Cue.AvisoVigia:
                cues.clip = clip;
                cues.volume = .73f;
                cues.Play();
                break;
            default:
                effects.PlayOneShot(clip, .67f);
                break;
        }
    }

    internal void StopWarning() => cues.Stop();

    internal void CollectCoin(Transform art)
    {
        coins.Add(new Coin { Art = art, Start = art.position, Scale = art.localScale, CollectedAt = Time.unscaledTime });
        Play(Cue.Moneda);
    }

    void LateUpdate()
    {
        if (ambience == null) return;
        ambience.volume = Mathf.MoveTowards(ambience.volume, ambientLevel, Time.unscaledDeltaTime * .7f);
        for (int i = coins.Count - 1; i >= 0; i--)
        {
            var coin = coins[i];
            float t = Mathf.Clamp01((Time.unscaledTime - coin.CollectedAt) / .24f);
            if (t >= 1f || player == null)
            {
                Destroy(coin.Art.gameObject);
                coins.RemoveAt(i);
                continue;
            }

            Vector3 end = player.position + Vector3.up * .52f;
            coin.Art.position = Vector3.Lerp(coin.Start, end, t * t) + Vector3.up * (Mathf.Sin(t * Mathf.PI) * .36f);
            coin.Art.localScale = coin.Scale * (1f - t * .55f);
        }
    }
}

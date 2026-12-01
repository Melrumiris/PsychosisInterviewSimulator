using UnityEngine;

/// <summary>
/// Plays short one-shot sound effects in 3D space, with a little random pitch and volume so
/// repeats don't sound identical. Each sound gets a temporary AudioSource that removes itself.
/// </summary>
public static class SfxPlayer
{
    public static void PlayAt(AudioClip clip, Vector3 position, float volume = 1f, float pitchJitter = 0.05f,
        float minDistance = 0.5f, float maxDistance = 12f)
    {
        PlayAtPitch(clip, position, volume, 1f + Random.Range(-pitchJitter, pitchJitter), minDistance, maxDistance);
    }

    public static void PlayAtPitch(AudioClip clip, Vector3 position, float volume, float pitch,
        float minDistance = 0.5f, float maxDistance = 12f)
    {
        if (clip == null || volume <= 0f) return;

        var go = new GameObject($"SFX {clip.name}");
        go.transform.position = position;

        var source = go.AddComponent<AudioSource>();
        source.clip = clip;
        source.volume = Mathf.Clamp01(volume);
        source.pitch = Mathf.Max(0.1f, pitch);
        source.spatialBlend = 1f;
        source.rolloffMode = AudioRolloffMode.Logarithmic;
        source.minDistance = minDistance;
        source.maxDistance = maxDistance;
        source.playOnAwake = false;
        source.Play();

        Object.Destroy(go, clip.length / source.pitch + 0.1f);
    }
}

/// <summary>
/// Hands out clips in a shuffled order and only reshuffles once every clip has been used,
/// so no variation repeats until all the others have played (and never twice in a row).
/// </summary>
public class ClipShuffler
{
    private readonly AudioClip[] clips;
    private readonly int[] order;
    private int position;
    private int lastPlayed = -1;

    public ClipShuffler(AudioClip[] clips)
    {
        this.clips = clips ?? new AudioClip[0];
        order = new int[this.clips.Length];
        for (int i = 0; i < order.Length; i++) order[i] = i;
        position = order.Length; // Shuffle on first use.
    }

    public bool IsEmpty => clips.Length == 0;

    public AudioClip Next()
    {
        if (clips.Length == 0) return null;
        if (clips.Length == 1) return clips[0];

        if (position >= order.Length)
        {
            Shuffle();
            position = 0;
        }

        lastPlayed = order[position++];
        return clips[lastPlayed];
    }

    private void Shuffle()
    {
        for (int i = order.Length - 1; i > 0; i--)
        {
            int j = Random.Range(0, i + 1);
            (order[i], order[j]) = (order[j], order[i]);
        }
        // Don't start the new round with the clip that just ended the previous one.
        if (order[0] == lastPlayed)
        {
            int swap = Random.Range(1, order.Length);
            (order[0], order[swap]) = (order[swap], order[0]);
        }
    }
}

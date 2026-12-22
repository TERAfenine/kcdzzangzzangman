using UnityEngine;

namespace ForestCleanup {
[System.Serializable]
public sealed class GameAudio {
    [SerializeField] AudioClip ambient, chase, clear;
    [SerializeField] AudioClip walk, run, wander, pursuit;
    [SerializeField] AudioClip scream, enter, leave, breathing;
    [SerializeField] AudioClip pickup;
    AudioSource pickupSource;
    [SerializeField] AudioClip[] voices;
    const float VoiceInterval = 15f;
    float voiceElapsed;
    AudioSource exploration, danger, steps, enemySteps, voice, cover, breath, ending;
    AudioClip walkLoop, wanderLoop, pursuitLoop;

    static AudioSource Source(GameObject owner, float volume, bool spatial = false) {
        var source = owner.AddComponent<AudioSource>();
        source.playOnAwake = false;
        source.volume = volume;
        if (spatial) {
            source.spatialBlend = 1f;
            source.dopplerLevel = 0f;
            source.rolloffMode = AudioRolloffMode.Linear;
            source.minDistance = 2f;
            source.maxDistance = 25f;
        }
        return source;
    }

    // The edited WAV exports share a timeline and include several seconds of tail silence.
    static AudioClip TrimTail(AudioClip clip) {
        if (!clip) return null;
        var samples = new float[clip.samples * clip.channels];
        if (!clip.GetData(samples, 0)) return clip;
        int last = samples.Length - 1;
        while (last >= 0 && Mathf.Abs(samples[last]) < .001f) last--;
        int frames = last / clip.channels + 1 + clip.frequency / 12;
        if (last < 0 || frames >= clip.samples - clip.frequency / 4) return clip;
        System.Array.Resize(ref samples, frames * clip.channels);
        var loop = AudioClip.Create(clip.name, frames, clip.channels, clip.frequency, false);
        loop.SetData(samples, 0);
        return loop;
    }

    public void Initialize(GameSession game) {
        walkLoop = TrimTail(walk);
        wanderLoop = TrimTail(wander);
        pursuitLoop = TrimTail(pursuit);
        exploration = Source(game.gameObject, .12f);
        danger = Source(game.gameObject, 0f);
        steps = Source(game.player.gameObject, .18f);
        enemySteps = Source(game.monster.gameObject, .6f, true);
        voice = Source(game.monster.gameObject, .55f, true);
        cover = Source(game.gameObject, .3f);
        breath = Source(game.gameObject, .15f);
        ending = Source(game.gameObject, .35f);
        pickupSource = Source(game.gameObject, .25f);
        Loop(exploration, ambient);
    }

    static void Loop(AudioSource source, AudioClip clip) {
        if (source.clip == clip) return;
        source.Stop();
        source.clip = clip;
        source.loop = true;
        if (clip) source.Play();
    }

    public void Tick(GameSession game, float dt) {
        var player = game.player;
        bool running = player.IsSprinting;
        steps.volume = running ? .24f : .18f;
        Loop(steps, !game.IsHidden && player.Moving ? (running ? run : walkLoop) : null);

        var monster = game.monster;
        bool active = monster.isActiveAndEnabled;
        bool chasing = active && !game.IsHidden && monster.State == MonsterBrain.Mode.Chase;
        exploration.volume = Mathf.MoveTowards(exploration.volume, chasing ? 0 : .12f, dt * .24f);
        danger.volume = Mathf.MoveTowards(danger.volume, chasing ? .28f : 0, dt * .56f);
        Loop(danger, chasing || danger.volume > 0 ? chase : null);
        if (!active) {
            voiceElapsed = 0;
            enemySteps.clip = null;
            voice.clip = null;
            return;
        }
        enemySteps.volume = chasing ? .7f : .6f;
        Loop(enemySteps, monster.Moving ? (chasing ? pursuitLoop : wanderLoop) : null);
        voiceElapsed += dt;
        if (voiceElapsed >= VoiceInterval && voices.Length > 0) {
            voiceElapsed -= VoiceInterval;
            voice.clip = voices[Random.Range(0, voices.Length)];
            voice.Play();
        }
    }

    public void PlayPickup() {
        if (!pickup) return;
        pickupSource.clip = pickup;
        pickupSource.Play();
    }

    public void Hide(bool hidden) {
        cover.clip = hidden ? enter : leave;
        cover.Play();
        Loop(breath, hidden ? breathing : null);
    }

    public void End(bool won) {
        exploration.Stop();
        danger.Stop();
        steps.Stop();
        pickupSource.Stop();
        if (enemySteps.isActiveAndEnabled) enemySteps.Stop();
        if (voice.isActiveAndEnabled) voice.Stop();
        cover.Stop();
        breath.Stop();
        ending.volume = won ? .35f : .45f;
        ending.clip = won ? clear : scream;
        ending.Play();
    }

    public void Dispose() {
        if (walkLoop && walkLoop != walk) Object.Destroy(walkLoop);
        if (wanderLoop && wanderLoop != wander) Object.Destroy(wanderLoop);
        if (pursuitLoop && pursuitLoop != pursuit) Object.Destroy(pursuitLoop);
    }
}
}

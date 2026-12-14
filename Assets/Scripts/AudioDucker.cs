using UnityEngine;

/// Quand une voix parle (narration, point d'interet, reponse), la musique et les ambiances baissent
/// en douceur pour que chaque mot soit compris, puis remontent.
public class AudioDucker : MonoBehaviour
{
    public AudioSource[] voices;
    [SerializeField] float duckedLevel = 0.45f;
    [SerializeField] float downSpeed = 2.5f;
    [SerializeField] float upSpeed = 0.6f;

    void Update()
    {
        bool talking = false;
        foreach (var v in voices) if (v != null && v.isPlaying) { talking = true; break; }
        float target = talking ? duckedLevel : 1f;
        SoundGroup.AmbientDuck = Mathf.MoveTowards(SoundGroup.AmbientDuck, target,
            Time.unscaledDeltaTime * (talking ? downSpeed : upSpeed));
    }

    void OnDestroy() => SoundGroup.AmbientDuck = 1f;
}

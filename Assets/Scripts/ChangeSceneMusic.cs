using UnityEngine;

public class ChangeSceneMusic : MonoBehaviour
{
    public AudioClip newMusic;

    void Start()
    {
        MusicManager.Instance.ChangeMusic(newMusic);
    }
}

using System.Collections;
using UnityEngine;
using UnityEngine.Networking;

public class MusicPlayer : MonoBehaviour
{
    private string[] tracks = { "theme1.mp3", "theme2.mp3" };

    // Called when the game starts
    [RuntimeInitializeOnLoadMethod]
    private static void Create()
    {
        var musicPlayer = new GameObject("MusicPlayer");
        DontDestroyOnLoad(musicPlayer);
        musicPlayer.AddComponent<MusicPlayer>();
    }

    // Loads the music tracks and plays them in a loop
    private IEnumerator Start()
    {
        var clips = new AudioClip[tracks.Length];
        for (int i = 0; i < tracks.Length; i++)
        {
            string path = "file://" + Application.streamingAssetsPath + "/Music/" + tracks[i];
            using var request = UnityWebRequestMultimedia.GetAudioClip(path, AudioType.MPEG);
            yield return request.SendWebRequest();
            clips[i] = DownloadHandlerAudioClip.GetContent(request);
        }

        var source = gameObject.AddComponent<AudioSource>();
        int current = 0;
        while (true)
        {
            source.clip = clips[current];
            source.Play();
            yield return new WaitUntil(() => !source.isPlaying && Application.isFocused);
            current = (current + 1) % clips.Length;
        }
    }
}

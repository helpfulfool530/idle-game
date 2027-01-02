using System.Collections;
using System.Runtime.InteropServices;
using UnityEngine;
using UnityEngine.Networking;

namespace LiberSeminum
{
    /// <summary>
    /// The music: one piece for the tavern, where the book is read between the years, and one for each wood. The pieces lie in
    /// StreamingAssets/Music and are fetched when they are first wanted, so that the game opens as fast as before.
    /// </summary>
    public sealed class Minstrels : MonoBehaviour
    {
        const float Loud = 0.36f, FadeOut = 1.2f, FadeIn = 2, Rest = 5;

        /// <summary>Set when no music is wanted. The piece goes on from where it was once they may play again.</summary>
        public bool Silent;
        /// <summary>From 0 to 1, as the player has set it.</summary>
        public float Volume = 1;

        AudioSource band;
        string wanted, playing;
        float loud, back, pause;
        bool fetching, halted;

#if UNITY_WEBGL && !UNITY_EDITOR
        [DllImport("__Internal")] static extern void HushWhenHidden();
#else
        static void HushWhenHidden() { }
#endif

        void Awake()
        {
            band = gameObject.AddComponent<AudioSource>();
            band.playOnAwake = false;
            HushWhenHidden();
        }

        /// <summary>Says which piece should be playing now. It may be said again and again.</summary>
        public void Play(string piece) => wanted = piece;

        /// <summary>For a while the music is soft, because something else is to be heard.</summary>
        public void StepBack(float seconds) => back = Mathf.Max(back, seconds);

        void Update()
        {
            if (AudioListener.pause) return; // nothing is heard, and the piece has not come to its end
            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.1f);
            back -= dt;
            bool here = wanted == playing && !Silent;
            float to = !here ? 0 : back > 0 ? 0.3f : 1;
            loud = Mathf.MoveTowards(loud, to, dt / (to < loud ? FadeOut : FadeIn));
            band.volume = loud * loud * Loud * Volume;
            if (wanted != playing)
            {
                if (loud <= 0 && !fetching && !Silent) StartCoroutine(Fetch(wanted));
                return;
            }
            if (!band.clip) return;
            if (Silent)
            {
                if (loud <= 0 && !halted) { band.Pause(); halted = true; }
                return;
            }
            if (halted) { band.UnPause(); halted = false; pause = 0; return; }
            // A piece that is over rests a little before it begins again.
            pause = band.isPlaying ? 0 : pause + dt;
            if (pause > Rest) { pause = 0; band.Play(); }
        }

        static string Address(string piece)
        {
            string at = Application.streamingAssetsPath + "/Music/" + piece + ".mp3";
            return at.Contains("://") ? at : new System.Uri(at).AbsoluteUri; // a folder's name may hold spaces
        }

        IEnumerator Fetch(string piece)
        {
            fetching = true;
            band.Stop();
            if (band.clip) { var old = band.clip; band.clip = null; Destroy(old); }
            using (var ask = UnityWebRequestMultimedia.GetAudioClip(Address(piece), AudioType.MPEG))
            {
                yield return ask.SendWebRequest();
                if (ask.result == UnityWebRequest.Result.Success)
                {
                    band.clip = DownloadHandlerAudioClip.GetContent(ask);
                    while (band.clip.loadState == AudioDataLoadState.Loading) yield return null;
                    band.Play();
                    halted = false;
                }
                else
                {
                    // Without its music the game goes on as well. Another piece may fare better.
                    Debug.LogWarning("The music " + piece + " did not come: " + ask.error);
                }
            }
            playing = piece;
            fetching = false;
        }
    }
}

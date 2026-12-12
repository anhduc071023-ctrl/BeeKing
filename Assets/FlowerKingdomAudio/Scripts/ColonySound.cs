using System;
using System.Collections.Generic;
using UnityEngine;

namespace FlowerKingdom.Audio {
    public sealed class ColonySound : MonoBehaviour {
        [Serializable] class ClipEntry { public string file, category; public bool loop; public string @event; }
        [Serializable] class Catalog { public ClipEntry[] clips; }
        readonly Dictionary<string,List<ClipEntry>> bank = new Dictionary<string,List<ClipEntry>>();
        readonly Dictionary<string,int> last = new Dictionary<string,int>();
        readonly Dictionary<string,AudioSource> loops = new Dictionary<string,AudioSource>();
        AudioSource[] voices;
        [Range(0,1)] public float effectsVolume = .85f, musicVolume = .6f;
        [Range(4,24)] public int voiceCount = 12;
        float musicDuckMul = 1f;

        /// <summary>
        /// Perceptual decibel-like volume curve (audio-design skill: square slider for natural human loudness perception, true mute at 0).
        /// </summary>
        public static float LinearToPerceptualGain(float slider01)
        {
            float c = Mathf.Clamp01(slider01);
            return c <= 0.001f ? 0f : c * c;
        }

        public void SetMusicDuckMultiplier(float mul)
        {
            musicDuckMul = Mathf.Clamp(mul, 0.15f, 1f);
            ApplyVolumes();
        }

        void Awake() {
            var data = Resources.Load<TextAsset>("ColonyAudio/Catalog");
            foreach(var clip in JsonUtility.FromJson<Catalog>(data.text).clips) {
                if(!bank.TryGetValue(clip.@event,out var list)) bank[clip.@event] = list = new List<ClipEntry>();
                list.Add(clip);
            }
            voices = new AudioSource[voiceCount];
            for(int i=0;i<voices.Length;i++) voices[i]=NewVoice();
        }
        AudioSource NewVoice() {
            var s=gameObject.AddComponent<AudioSource>(); s.playOnAwake=false; s.spatialBlend=0; return s;
        }
        static float GetCategoryGain(string category, string id) {
            if (category == "Combat") return (id == "GuardStrike" || id == "Hit") ? 0.34f : 0.56f;
            if (category == "Ambience") return 0.44f;
            if (category == "UI") {
                if (id == "UI_DialogueStep") return 0.32f;
                if (id == "UI_DialogueOpen" || id == "UI_DialogueAlert") return 0.42f;
                return 0.48f;
            }
            return 0.70f;
        }
        static float GetEventPitch(string category, string id) {
            if (id == "UI_DialogueStep") return UnityEngine.Random.Range(0.95f, 1.05f);
            if (id == "UI_DialogueOpen") return 0.96f;
            if (id == "UI_DialogueAlert") return 0.88f;
            if (category == "UI") return UnityEngine.Random.Range(0.97f, 1.03f);
            if (category == "Combat") return UnityEngine.Random.Range(0.92f, 1.09f);
            if (category == "Fauna") return UnityEngine.Random.Range(0.94f, 1.06f);
            return UnityEngine.Random.Range(0.96f, 1.04f);
        }
        public void Play(string id) {
            if(!bank.TryGetValue(id,out var set)) { Debug.LogWarning("Unknown colony audio "+id,this); return; }
            if(set[0].loop) { StartLoop(id); return; }
            bool warning=set[0].category=="Fauna" && (id.Contains("Warning") || id.Contains("Boss") || id=="BorerEggCrack" || id=="AntTrail");
            AudioSource voice=Array.Find(voices,s=>!s.isPlaying);
            if(!voice && warning) voice=Array.Find(voices,s=>s.priority>=100);
            if(!voice)return;
            int index=UnityEngine.Random.Range(0,set.Count);
            if(set.Count>1 && last.TryGetValue(id,out var previous) && index==previous) index=(index+1)%set.Count;
            last[id]=index; voice.Stop();voice.priority=warning?25:128;
            voice.ignoreListenerPause=set[0].category=="UI";
            voice.pitch=GetEventPitch(set[0].category, id);
            voice.volume=LinearToPerceptualGain(effectsVolume) * GetCategoryGain(set[0].category, id);
            voice.clip=Resources.Load<AudioClip>(set[index].file);voice.Play();
        }
        public void StartLoop(string id) {
            if(loops.ContainsKey(id)||!bank.TryGetValue(id,out var set)||!set[0].loop)return;
            if(set[0].category=="Music") {
                foreach(var existing in new List<string>(loops.Keys)) if(bank[existing][0].category=="Music")StopLoop(existing);
            }
            var s=NewVoice();s.loop=true;
            s.volume=(set[0].category=="Music"?LinearToPerceptualGain(musicVolume)*musicDuckMul:LinearToPerceptualGain(effectsVolume)*GetCategoryGain(set[0].category,id));
            s.clip=Resources.Load<AudioClip>(set[0].file);loops.Add(id,s);s.Play();
        }
        public void StopLoop(string id) { if(loops.TryGetValue(id,out var s)){s.Stop();Destroy(s);loops.Remove(id);} }
        public void SetMusicVolume(float value){musicVolume=Mathf.Clamp01(value);ApplyVolumes();}
        public void SetEffectsVolume(float value){effectsVolume=Mathf.Clamp01(value);ApplyVolumes();}
        void ApplyVolumes(){
            float musGain = LinearToPerceptualGain(musicVolume) * musicDuckMul;
            float sfxGain = LinearToPerceptualGain(effectsVolume);
            foreach(var e in loops)e.Value.volume=bank[e.Key][0].category=="Music"?musGain:sfxGain*GetCategoryGain(bank[e.Key][0].category,e.Key);
        }
    }
}

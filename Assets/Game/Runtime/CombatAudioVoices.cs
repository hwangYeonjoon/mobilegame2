using UnityEngine;
namespace ScrapGuard
{
    // A small fixed voice pool keeps dense combat from stacking unlimited one-shots.
    public sealed class CombatAudioVoices
    {
        readonly AudioSource[] voices=new AudioSource[6];
        readonly int[] importance=new int[6];
        readonly float[] started=new float[6];
        int serial;
        static readonly float[] pitches={.96f,1.025f,.99f,1.045f,1f};
        public CombatAudioVoices(GameObject owner)
        {
            for(int i=0;i<voices.Length;i++)
            {voices[i]=owner.AddComponent<AudioSource>();voices[i].playOnAwake=false;voices[i].spatialBlend=0;}
        }
        public void Stop(){foreach(var voice in voices)if(voice!=null)voice.Stop();}
        public void Play(AudioClip clip,float volume,int priority,bool variation=true)
        {
            if(clip==null)return;
            int slot=-1,lowest=-1;float now=Time.unscaledTime;
            for(int i=0;i<voices.Length;i++)
            {
                if(!voices[i].isPlaying){if(slot<0)slot=i;continue;}
                // Coalesce identical impacts from the same simulation/render burst.
                if(voices[i].clip==clip&&now-started[i]<.075f)return;
                if(lowest<0||importance[i]<importance[lowest]||importance[i]==importance[lowest]&&started[i]<started[lowest])lowest=i;
            }
            if(slot<0){if(lowest<0||importance[lowest]>=priority)return;slot=lowest;}
            if(priority>=60)
                for(int i=0;i<voices.Length;i++)if(voices[i].isPlaying&&importance[i]<priority)voices[i].volume=Mathf.Min(voices[i].volume,.1f);
            var source=voices[slot];source.Stop();source.clip=clip;
            source.pitch=variation?pitches[serial++%pitches.Length]:1;
            source.volume=Mathf.Clamp(volume,0,.65f);source.priority=256-priority;
            importance[slot]=priority;started[slot]=now;source.Play();
        }
    }
}

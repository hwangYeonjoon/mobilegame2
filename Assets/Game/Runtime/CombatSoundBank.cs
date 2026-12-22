using UnityEngine;
namespace ScrapGuard
{
    // CC0 Kenney recordings. See ArtSource/Audio/LICENSES.md for source and hashes.
    public static class CombatSoundBank
    {
        static readonly string[] names={"Hit","Break","Pickup","Growth","Shot","Heavy","Shield","Arc","Frost","Ultimate","Repair","Assembly","FrostImpact","WinterArrival"};
        static readonly AudioClip[] clips=new AudioClip[14];
        public static AudioClip Get(int id)
        {id=Mathf.Clamp(id,0,names.Length-1);if(clips[id]==null)clips[id]=Resources.Load<AudioClip>("Audio/Licensed/"+names[id]);return clips[id];}
    }
}

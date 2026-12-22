using ScrapGuard.Core;
using UnityEngine;
using UnityEngine.UI;
namespace ScrapGuard
{
    public partial class GameApp
    {
        AudioClip hitSound,breakSound,pickupSound,growthSound;
        CombatAudioVoices combatVoices;
        float nextRobotAudio,musicDuckUntil,impactAt=-10,impactStrength;
        float nextHitAudio,nextBreakAudio,nextPickupAudio,lastStreakKill;
        int streak,lastFeedbackLevel,lastFeedbackXp;
        Text streakLabel,combatNotice;
        float noticeUntil,nextGrowthAudio;string activeBattleNotice="";
        readonly System.Collections.Generic.Queue<string> battleNotices=new System.Collections.Generic.Queue<string>();
        void SetupBattleFeedback()
        {
            if(combatVoices==null)combatVoices=new CombatAudioVoices(gameObject);combatVoices.Stop();
            nextRobotAudio=musicDuckUntil=0;impactAt=-10;impactStrength=0;
            nextHitAudio=nextBreakAudio=nextPickupAudio=0;lastStreakKill=-10;streak=0;
            lastFeedbackLevel=1;lastFeedbackXp=0;noticeUntil=nextGrowthAudio=0;activeBattleNotice="";battleNotices.Clear();
            combatNotice=Ui.Label(screen,"",55,237,430,45,17,Ui.Mint,TextAnchor.MiddleCenter);
            var shadow=combatNotice.gameObject.AddComponent<Shadow>();shadow.effectColor=new Color(0,0,0,.85f);shadow.effectDistance=new Vector2(1,-1);
            streakLabel=Ui.Label(screen,"",24,761,492,27,16,Ui.Gold,TextAnchor.MiddleCenter);
            if(hitSound!=null)return;
            hitSound=CombatSoundBank.Get(0);breakSound=CombatSoundBank.Get(1);
            pickupSound=CombatSoundBank.Get(2);growthSound=CombatSoundBank.Get(3);
        }
        void FeedbackSound(AudioClip clip)
        {
            int priority=clip==hitSound?10:clip==pickupSound?15:clip==breakSound?30:clip==growthSound?70:25;
            CombatSound(clip,priority<=15?.24f:priority==30?.34f:.42f,priority);
        }
        void CombatSound(AudioClip clip,float gain,int priority,bool variation=true)
        {
            if(!State.sound||clip==null||smokeCapturing)return;
            if(combat!=null&&!combat.Ended)
            {
                if(battlePaused||networkBusy||adBusy)return;
                if(combatVoices==null)combatVoices=new CombatAudioVoices(gameObject);
                combatVoices.Play(clip,gain,priority,variation);
                if(priority>=60)musicDuckUntil=Mathf.Max(musicDuckUntil,Time.unscaledTime+(priority>=80?.65f:.18f));
            }
            else if(audioSource!=null)audioSource.PlayOneShot(clip,gain);
        }
        void CombatImpulse(float strength)
        {impactAt=combat.Elapsed;impactStrength=Mathf.Min(strength,2.4f);}
        Vector2 ImpactOffset()
        {
            if(visualBudget.Compact||PlayerPrefs.GetInt("scrapguard.impact.motion",1)==0)return Vector2.zero;
            float t=Mathf.Clamp01(1-(combat.Elapsed-impactAt)/.16f);
            return new Vector2(Mathf.Sin(combat.Elapsed*105),Mathf.Cos(combat.Elapsed*91))*(impactStrength*t*t);
        }
        void HitFeedback()
        {
            if(combat.Elapsed>=nextHitAudio){nextHitAudio=combat.Elapsed+.1f;FeedbackSound(hitSound);}
        }
        void EventFeedback(BattleEffect effect)
        {
            if(effect.robot&&(effect.kind==4||effect.kind>=11)&&combat.Elapsed>=nextRobotAudio)
            {
                nextRobotAudio=combat.Elapsed+.22f;
                bool winter=combat.MachineDesign==ScrapGuard.Core.WinterDelivery.Robot;
                int frame=ScrapGuard.Core.RobotAssembly.Frame(combat.MachineDesign);
                CombatSound(CombatSoundBank.Get(winter?12:frame==0?5:frame==1?1:6),.52f,60);
                CombatImpulse(frame==0?1.7f:1.1f);
                if(!visualBudget.Compact)PulseHaptics(12);
            }
            if(effect.kind==1)PulseHaptics(20);
            if(effect.kind==5)
            {
                streak=combat.Elapsed-lastStreakKill<2.5f?streak+1:1;lastStreakKill=combat.Elapsed;
                if(combat.Elapsed>=nextBreakAudio){nextBreakAudio=combat.Elapsed+.13f;FeedbackSound(breakSound);}
            }
            if(effect.kind==7)
            {
                if(battleNotices.Count<4)battleNotices.Enqueue(effect.text);
                if(combat.Elapsed>=nextGrowthAudio){nextGrowthAudio=combat.Elapsed+.15f;FeedbackSound(growthSound);}
            }
        }
        void RenderBattleFeedback()
        {
            if(combat.Elapsed>=noticeUntil)
            {
                activeBattleNotice=battleNotices.Count>0?battleNotices.Dequeue():"";
                if(activeBattleNotice!="")noticeUntil=combat.Elapsed+2;
            }
            if(combat.Level>lastFeedbackLevel)FeedbackSound(growthSound);
            else if(combat.Xp>lastFeedbackXp && combat.Elapsed>=nextPickupAudio){nextPickupAudio=combat.Elapsed+.16f;FeedbackSound(pickupSound);particles.Burst(combat.Position,2,Ui.Mint,32,2);}
            lastFeedbackLevel=combat.Level;lastFeedbackXp=combat.Xp;
            streakLabel.text=streak>=10 && combat.Elapsed-lastStreakKill<2.5f?streak+" 연속 처치"+(streak>=10?" · 고철 소나기!":""):"";
        }
    }
    public sealed class RewardReveal : MonoBehaviour
    {
        float started;Text label;string full;Color tint;
        public void Initialize(Text text){label=text;full=text.text;tint=text.color;started=Time.unscaledTime;}
        void Update()
        {
            if(label==null)return;
            float t=Mathf.Clamp01((Time.unscaledTime-started)/.35f);label.color=new Color(tint.r,tint.g,tint.b,tint.a*t);
            label.rectTransform.localScale=Vector3.one*Mathf.Lerp(.9f,1,t);
            if(t>=1){label.text=full;enabled=false;}
        }
    }
}

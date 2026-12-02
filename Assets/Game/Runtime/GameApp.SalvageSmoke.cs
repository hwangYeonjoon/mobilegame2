using System;
using System.Collections;
using System.IO;
using ScrapGuard.Core;
using UnityEngine;
namespace ScrapGuard
{
    public partial class GameApp
    {
        IEnumerator SalvageSmoke()
        {
            DismissTitleScreen();CloseModal();soakDriving=true;
            int oldGoal=SavedRobotGoal;PlayerPrefs.DeleteKey(RobotGoalKey);
            foreach(string language in new[]{"ko","en"})
            {
                Localization.SetLanguage(language,false);combat=null;Show("home");yield return CaptureLanguage(language+"-01-home");
                OpenBattle(0,"salvage-ui-fixture-"+language,17,false);battlePaused=true;
                RobotAssembler(RobotAssembly.DefaultDesign);yield return CaptureLanguage(language+"-02-assembler");
                robotSupportOptions=true;RobotAssembler(1);yield return CaptureLanguage(language+"-03-options");
                CloseModal();robotMenuOpen=false;battlePaused=true;
                // Isolated presentation fixture only. Never used in production or marketing.
                for(int i=0;i<5;i++)combat.Pickups.Add(new Pickup{id=9900+i,position=combat.Position+new V2((i-2)*45,-100),part=i>=2?i-2:-1,heal=i==1,xp=2});
                RenderBattle();yield return CaptureLanguage(language+"-04-pickups");
                combat.Abandon();ShowResult();yield return CaptureLanguage(language+"-05-result");
            }
            Localization.SetLanguage("ko",false);combat=null;Show("home");
#if !UNITY_ANDROID
            Screen.SetResolution(360,800,false);yield return new WaitForSecondsRealtime(.3f);
            Show("home");yield return CaptureLanguage("ko-08-tall-home");
            Screen.SetResolution(540,960,false);yield return new WaitForSecondsRealtime(.3f);
            Show("home");
#endif
            var initial=JsonUtility.FromJson<GameState>(JsonUtility.ToJson(State));
            OpenBattle(0,"salvage-natural-043",17,false);battlePaused=false;
            float firstCraft=-1,firstRide=-1;bool readyCaptured=false,rideCaptured=false;
            for(int frame=0;frame<3600&&!combat.Ended;frame++)
            {
                if(combat.Choosing){int choice=combat.Choices[0];combat.Choose(choice);recorder.Choose(choice);}
                int ready=ReadyRobotDesign();
                if(ready>0&&combat.CanActivateMachine)
                {
                    if(!readyCaptured){RenderBattle();yield return CaptureLanguage("natural-06-parts-ready");readyCaptured=true;}
                    RobotAssembler(ready);ConfirmRobotPlan(ready,true);if(firstCraft<0)firstCraft=combat.Elapsed;
                }
                else if(combat.CanActivateMachine&&combat.RobotPlanned){combat.ActivateMachine();recorder.Machine();}
                if(combat.MachineTime>0&&combat.RobotRank(combat.MachineDesign)>0&&!rideCaptured)
                {firstRide=combat.Elapsed;RenderBattle();yield return CaptureLanguage("natural-07-first-robot");rideCaptured=true;}
                if(combat.CanUltimate){combat.UseUltimate();recorder.Ultimate();}
                combat.Tick(ReplayRecorder.Step,recorder.Move(BossProbeMovement()));RenderBattle();
                if(frame%3==0)yield return null;
                if(combat.Elapsed>90&&rideCaptured)break;
            }
            if(firstRide<0)smokeErrors.Add("Fresh automated run did not assemble and pilot a specialized robot");
            if(!combat.Ended)combat.Abandon();
            var probe=new AssaultReplayProbe{state=initial,steps=recorder.Steps,id=combat.RunId,mode=combat.Mode,stage=0,seed=17,kills=combat.Kills,machines=combat.MachinesBuilt,waves=combat.WaveNumber,hp=combat.Hp,seconds=combat.Elapsed,won=combat.Won};
            File.WriteAllText(Path.Combine(smokeOutput,"runtime-replay-salvage.json"),JsonUtility.ToJson(probe));
            File.WriteAllText(Path.Combine(smokeOutput,"first-assembly.txt"),"Automated seed 17, not human validation\nfirstCraft="+firstCraft+"\nfirstRide="+firstRide+"\nseconds="+combat.Elapsed+"\nkills="+combat.Kills);
            File.WriteAllText(Path.Combine(smokeOutput,"texts.txt"),localizationEvidence.ToString());
            File.WriteAllText(Path.Combine(smokeOutput,"report.txt"),"Salvage UI errors: "+smokeErrors.Count+"\n"+string.Join("\n",smokeErrors));
            if(oldGoal>0)PlayerPrefs.SetInt(RobotGoalKey,oldGoal);else PlayerPrefs.DeleteKey(RobotGoalKey);
            Debug.Log("SALVAGE_SMOKE_COMPLETE errors="+smokeErrors.Count);Application.Quit(smokeErrors.Count==0?0:1);
        }
    }
}

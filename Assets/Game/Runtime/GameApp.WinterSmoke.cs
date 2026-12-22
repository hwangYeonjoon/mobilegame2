using System.Collections;
using System.IO;
using ScrapGuard.Core;
using UnityEngine;
using UnityEngine.UI;
namespace ScrapGuard
{
    public partial class GameApp
    {
        IEnumerator WinterSmoke()
        {
            DismissTitleScreen();CloseModal();
            foreach(string language in new[]{"ko","en"})
            {
                Localization.SetLanguage(language,false);Show("home");yield return CaptureLanguage(language+"-01-home-news");
                NoticePanel();yield return CaptureLanguage(language+"-02-notice");
                RenderMailbox();yield return CaptureLanguage(language+"-03-offline-mailbox");
                foreach(var button in modal.GetComponentsInChildren<Button>())
                    if((button.name=="선물 받기"||button.name=="모두 받기")&&button.interactable)smokeErrors.Add("Offline mail claim was enabled");
                RobotCodexDetail(WinterDelivery.Robot);yield return CaptureLanguage(language+"-04-locked-robot");
            }
            Store.Change(e=>{e.State.testProgress=true;e.State.ownedCosmetics.Add(WinterDelivery.Blueprint);return CommandResult.Ok("QA winter entitlement fixture");});
            foreach(string language in new[]{"ko","en"})
            {
                Localization.SetLanguage(language,false);RobotCodexDetail(WinterDelivery.Robot);yield return CaptureLanguage(language+"-05-owned-robot");
                SetRobotGoal(WinterDelivery.Robot);if(SavedRobotGoal!=WinterDelivery.Robot)smokeErrors.Add("Claimed winter blueprint cannot be a goal");
                OpenBattle(0,"winter-ui-fixture",17,false);battlePaused=true;
                if(robotTargetDesign!=WinterDelivery.Robot||combat.RobotPlansBuilt!=0)smokeErrors.Add("Winter goal should not auto-grant a battle robot");
                RobotAssembler(WinterDelivery.Robot);yield return CaptureLanguage(language+"-06-assembly");CloseModal();battlePaused=false;
                for(int p=0;p<3;p++)combat.Pickups.Add(new Pickup{id=9000+p,position=combat.Position,part=p,partCount=8});
                combat.Pickups.Add(new Pickup{id=9010,position=combat.Position,xp=40});
                combat.Tick(ReplayRecorder.Step,new V2());while(combat.Choosing)combat.Choose(combat.Choices[0]);
                if(!combat.PlanRobot(WinterDelivery.Robot,true)||!combat.ActivateMachine(WinterDelivery.Robot))smokeErrors.Add("Winter UI fixture failed to board");
                combat.Tick(ReplayRecorder.Step,new V2());RenderBattle();battlePaused=true;yield return CaptureLanguage(language+"-07-winter-impact");
                AudioOptions();yield return CaptureLanguage(language+"-08-audio-options");CloseModal();combat=null;battlePaused=false;
            }
            File.WriteAllText(Path.Combine(smokeOutput,"report.txt"),"Winter UI errors: "+smokeErrors.Count+"\n"+string.Join("\n",smokeErrors));
            Debug.Log("WINTER_SMOKE_COMPLETE errors="+smokeErrors.Count);Application.Quit(smokeErrors.Count==0?0:1);
        }
    }
}

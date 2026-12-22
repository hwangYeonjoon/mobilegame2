using System;
using System.Collections;
using System.IO;
using ScrapGuard.Core;
using UnityEngine;
using UnityEngine.UI;
namespace ScrapGuard
{
    public partial class GameApp
    {
        IEnumerator WinterCloudSmoke()
        {
            string endpoint="";var args=Environment.GetCommandLineArgs();
            for(int i=0;i+1<args.Length;i++)if(args[i]=="-winterEndpoint")endpoint=args[i+1];
            if(!Uri.TryCreate(endpoint,UriKind.Absolute,out var uri)||!uri.IsLoopback||uri.Scheme!="http")
                throw new InvalidOperationException("Winter cloud smoke requires an explicit loopback test server");
            DismissTitleScreen();CloseModal();while(checkingRelease||cloud.Busy)yield return null;
            cloud.Session.enabled=false;Store=localStore;Localization.SetLanguage("ko",false);
            ServerReply connected=null;
            yield return cloud.Connect(endpoint,CloudClient.NewSecret(),true,r=>connected=r);
            if(connected==null||!connected.success)throw new InvalidOperationException("Local winter server connection failed");
            ApplyRemote(connected);Show("home");yield return CaptureLanguage("ko-01-mail-badge");
            NoticePanel();yield return CaptureLanguage("ko-02-notice");OpenMailbox();yield return CouponSmokeWait();
            yield return CaptureLanguage("ko-03-claimable");int gold=State.gold,parts=State.parts;
            ClickVisibleButton("선물 받기");yield return CouponSmokeWait();
            if(!WinterDelivery.Owned(State)||State.gold!=gold+500||State.parts!=parts+5||PendingMailCount!=0)smokeErrors.Add("Mailbox UI failed to claim exact server reward");
            yield return CaptureLanguage("ko-04-received");ClickVisibleButton("눈꽃 수호기를 목표로 · 출격 준비");
            if(SavedRobotGoal!=WinterDelivery.Robot)smokeErrors.Add("Mailbox reward CTA did not select the new robot goal");
            yield return CaptureLanguage("ko-05-goal");
            cloud=new CloudClient(Path.GetDirectoryName(cloudCachePath));cloudReady=false;
            yield return cloud.Connect(endpoint,cloud.Session.secret,false,r=>connected=r);ApplyRemote(connected);
            if(!WinterDelivery.Owned(State)||string.IsNullOrEmpty(CurrentMailbox?.mails?.Find(m=>m.id==WinterDelivery.MailId)?.claimedAt))smokeErrors.Add("Mailbox receipt or ownership missing after client restart");
            ServerReply duplicate=null;yield return SubmitCloud(new GameCommand("mail_claim","all"),r=>duplicate=r);
            if(duplicate.success||State.gold!=gold+500||State.parts!=parts+5)smokeErrors.Add("Claim-all bypassed duplicate receipt");
            foreach(string language in new[]{"ko","en"})
            {
                Localization.SetLanguage(language,false);RenderMailbox();yield return CaptureLanguage(language+"-06-history");
                foreach(var button in modal.GetComponentsInChildren<Button>())
                    if(button.name=="모두 받기"&&button.interactable)smokeErrors.Add("Claim-all enabled after receipt");
            }
            File.WriteAllText(Path.Combine(smokeOutput,"texts.txt"),localizationEvidence.ToString());
            File.WriteAllText(Path.Combine(smokeOutput,"report.txt"),"Winter cloud UI errors: "+smokeErrors.Count+"\n"+string.Join("\n",smokeErrors));
            Debug.Log("WINTER_CLOUD_SMOKE_COMPLETE errors="+smokeErrors.Count);Application.Quit(smokeErrors.Count==0?0:1);
        }
    }
}

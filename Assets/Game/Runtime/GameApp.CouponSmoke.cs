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
        IEnumerator CouponSmoke()
        {
            // Run only against an explicitly supplied loopback server and isolated profile.
            string endpoint = "";
            var args = Environment.GetCommandLineArgs();
            for (int i = 0; i + 1 < args.Length; i++) if (args[i] == "-couponEndpoint") endpoint = args[i + 1];
            if (!Uri.TryCreate(endpoint, UriKind.Absolute, out var uri) || !uri.IsLoopback || uri.Scheme != "http")
                throw new InvalidOperationException("Coupon smoke requires an explicit local test server");
            DismissTitleScreen(); CloseModal();
            while (checkingRelease || cloud.Busy) yield return null;
            cloud.Session.enabled = false; Store = localStore;
            Localization.SetLanguage("ko", false);
            CouponPanel(); yield return CaptureLanguage("ko-01-offline");
            ServerReply connected = null;
            yield return cloud.Connect(endpoint, CloudClient.NewSecret(), true, r => connected = r);
            if (connected == null || !connected.success) throw new InvalidOperationException("Local coupon server connection failed");
            ApplyRemote(connected);
            shopTab = 2; Show("shop"); yield return CaptureLanguage("ko-02-shop");
            ClickVisibleButton("쿠폰 등록"); yield return CaptureLanguage("ko-03-entry");
            int gold = State.gold, parts = State.parts;
            modal.GetComponentInChildren<InputField>().text = "  sgyt  ";
            ClickVisibleButton("쿠폰 보상 받기");
            yield return CouponSmokeWait();
            if (State.gold != gold + 500 || State.parts != parts + 5 || !State.heroes[HeroCatalog.Rivet].unlocked) smokeErrors.Add("Coupon UI did not grant configured reward and Rivet");
            yield return CaptureLanguage("ko-04-received");
            ClickVisibleButton("리벳으로 출격 준비"); yield return CouponSmokeWait();yield return CaptureLanguage("ko-05-rivet-home");
            if(State.selectedHero!=HeroCatalog.Rivet)smokeErrors.Add("Coupon reward button did not select Rivet");
            // Recreate the client from disk, reconnect, then submit another channel's code.
            cloud = new CloudClient(Path.GetDirectoryName(cloudCachePath)); cloudReady = false;
            yield return cloud.Connect(endpoint, cloud.Session.secret, false, r => connected = r);
            ApplyRemote(connected);
            foreach (string language in new[] { "ko", "en" })
            {
                Localization.SetLanguage(language, false); Settings(); yield return CaptureLanguage(language + "-06-settings");
                ClickVisibleButton("쿠폰 등록"); yield return CaptureLanguage(language + "-07-entry");
                modal.GetComponentInChildren<InputField>().text = "SGTT";
                ClickVisibleButton("쿠폰 보상 받기"); yield return CouponSmokeWait();
                if (State.gold != gold + 500 || State.parts != parts + 5) smokeErrors.Add("Another channel granted a second reward after client restart");
                bool duplicateShown = Array.Exists(modal.GetComponentsInChildren<LocalizedText>(), t => t.Source.StartsWith("이미 이 캠페인의 보상을 받았어요."));
                if (!duplicateShown) smokeErrors.Add("Duplicate coupon explanation not displayed");
                yield return CaptureLanguage(language + "-08-duplicate");
            }
            CouponPanel(); modal.GetComponentInChildren<InputField>().text = "UNREGISTERED";
            ClickVisibleButton("쿠폰 보상 받기"); yield return CouponSmokeWait(); yield return CaptureLanguage("en-09-unknown");
            RenderCouponPanel("자력 회수원 리벳이 합류했어요!\n쿠폰 보상 지급 완료 · 골드 500 · 부품 5", true);
            yield return CaptureLanguage("en-10-received-layout");
            HeroMotionRoom(HeroCatalog.Rivet);yield return CaptureLanguage("en-11-rivet-motion");
            CloseModal();soakDriving=true;
            var initial=JsonUtility.FromJson<GameState>(JsonUtility.ToJson(State));
            OpenBattle(0,"rivet-runtime",17,false);battlePaused=false;
            bool capturedPulse=false,capturedUltimate=false;
            for(int frame=0;frame<1800&&!combat.Ended;frame++)
            {
                if(combat.Choosing){int skill=combat.Choices[0];combat.Choose(skill);recorder.Choose(skill);}
                if(combat.CanUltimate){combat.UseUltimate();recorder.Ultimate();RenderBattle();if(!capturedUltimate){yield return CaptureLanguage("en-13-rivet-ultimate");capturedUltimate=true;}}
                combat.Tick(ReplayRecorder.Step,recorder.Move(BossProbeMovement()));RenderBattle();
                if(combat.IdentityUses>0&&!capturedPulse){yield return CaptureLanguage("en-12-rivet-pulse");capturedPulse=true;}
                if(frame%3==0)yield return null;
                if(capturedUltimate&&combat.Elapsed>35)break;
            }
            if(!capturedPulse||!capturedUltimate)smokeErrors.Add("Rivet pulse or ultimate not exercised");
            if(!combat.Ended)combat.Abandon();
            var probe=new AssaultReplayProbe{state=initial,steps=recorder.Steps,id=combat.RunId,mode=combat.Mode,stage=0,seed=17,kills=combat.Kills,machines=combat.MachinesBuilt,waves=combat.WaveNumber,hp=combat.Hp,seconds=combat.Elapsed,won=combat.Won};
            File.WriteAllText(Path.Combine(smokeOutput,"runtime-replay-rivet.json"),JsonUtility.ToJson(probe));
            File.WriteAllText(Path.Combine(smokeOutput, "texts.txt"), localizationEvidence.ToString());
            File.WriteAllText(Path.Combine(smokeOutput, "report.txt"), "Coupon UI errors: " + smokeErrors.Count + "\n" + string.Join("\n", smokeErrors));
            Debug.Log("COUPON_SMOKE_COMPLETE errors=" + smokeErrors.Count);
            Application.Quit(smokeErrors.Count == 0 ? 0 : 1);
        }
        IEnumerator CouponSmokeWait()
        {
            float until = Time.realtimeSinceStartup + 25;
            while (networkBusy && Time.realtimeSinceStartup < until) yield return null;
            if (networkBusy) throw new TimeoutException("Coupon test request did not finish");
            yield return null;
        }
    }
}

using System;
using System.Collections;
using ScrapGuard.Core;
using UnityEngine;
namespace ScrapGuard
{
    public partial class GameApp
    {
        float mailboxReceived=-1000;
        UnityEngine.UI.Button noticeEntry;
        MailboxSnapshot CurrentMailbox {get{return Online&&cloudReady?cloud.Latest?.mailbox:null;}}
        bool MailboxFresh {get{return CurrentMailbox!=null&&Time.realtimeSinceStartup-mailboxReceived<300;}}
        int PendingMailCount {get{return MailboxFresh&&CurrentMailbox.mails!=null?CurrentMailbox.mails.FindAll(m=>m!=null&&m.claimable&&string.IsNullOrEmpty(m.claimedAt)).Count:0;}}
        bool UnreadWinterNotice {get{return PlayerPrefs.GetInt("scrapguard.notice."+WinterDelivery.NoticeId,0)==0;}}
        string MailEntryText {get{return "공지 · 우편"+(PendingMailCount>0?"\n선물 "+PendingMailCount:UnreadWinterNotice?"\nNEW":"");}}
        void RefreshMailEntry(){if(noticeEntry!=null)noticeEntry.GetComponentInChildren<UnityEngine.UI.Text>().text=MailEntryText;}
        void NoticePanel()
        {
            var notice=CurrentMailbox?.notices?.Find(n=>n!=null&&n.id==WinterDelivery.NoticeId)??WinterDelivery.Notice();
            PlayerPrefs.SetInt("scrapguard.notice."+notice.id,1);PlayerPrefs.Save();
            RefreshMailEntry();
            var card=Dialog("공지",notice.title,850);
            RobotRigView.Draw(card,163,124,166,WinterDelivery.Robot,1);
            var body=Ui.Scroll(card,24,308,444,365,430);
            Ui.Label(body,notice.body,8,0,428,425,18,Ui.Ink);
            Ui.Button(card,"우편함 · 크리스마스 선물 확인",24,704,444,55,OpenMailbox,Ui.Mint,true,19);
            Ui.Label(card,"수령 후 영구 보유 · 서버 계정당 한 번",24,777,444,32,16,Ui.Muted,TextAnchor.MiddleCenter);
        }
        void OpenMailbox()
        {
            if(networkBusy||adBusy)return;
            RenderMailbox();
            if(Online&&cloudReady&&cloud.Pending==null)StartCoroutine(RefreshMailbox());
        }
        IEnumerator RefreshMailbox()
        {
            SetNetworkBusy(true);ServerReply reply=null;
            yield return cloud.RefreshState(r=>reply=r);
            if(reply!=null)ApplyRemote(reply);
            SetNetworkBusy(false);
            RenderMailbox(reply!=null&&reply.success?null:reply?.message??"연결을 확인한 뒤 다시 시도해 주세요.");
        }
        void RenderMailbox(string message=null)
        {
            var box=CurrentMailbox;
            var mail=box?.mails?.Find(m=>m!=null&&m.id==WinterDelivery.MailId);
            bool claimed=!string.IsNullOrEmpty(mail?.claimedAt);
            bool ready=mail!=null&&mail.claimable&&!claimed&&MailboxFresh&&cloud.Pending==null&&string.IsNullOrEmpty(State.activeRun);
            var card=Dialog("우편함","선물을 미리 보고 수령하세요. 수령 기록은 계정에 남아요.",870);
            RobotRigView.Draw(card,24,126,180,WinterDelivery.Robot,1);
            Ui.Label(card,"눈꽃 수호기",220,143,248,37,25,Ui.Mint);
            Ui.Label(card,"설계 영구 해금\n골드 500 · 공용 부품 5",220,195,248,72,18,Ui.Gold);
            Ui.Label(card,RobotAssembly.Detail(WinterDelivery.Robot),24,321,444,61,18,Ui.Ink);
            Ui.Label(card,"받은 뒤 조립 목표로 선택하세요.\n다음 전투에서 장갑 4개를 모아 조립할 수 있어요.",24,400,444,66,17,Ui.Ink);
            Ui.Label(card,"수령 마감: 2027년 1월 11일 23:59 (한국 시간)",24,480,444,42,15,Ui.Muted);
            string status=message??(claimed?"수령 완료 · 계정을 복구해도 기록이 유지돼요.":!Online?"선물을 받으려면 서버 계정에 연결해 주세요.":
                !cloudReady||cloud.Pending!=null?"미확인 요청을 계정 화면에서 동기화해 주세요.":!string.IsNullOrEmpty(State.activeRun)?"진행 중인 작전을 마친 뒤 우편을 받아 주세요.":
                !MailboxFresh||mail==null?"최신 우편을 동기화해 주세요.":!mail.claimable?"우편 수령 기간이 아니에요.":"받을 수 있는 선물이 있어요.");
            DateTimeOffset claimedTime;
            if(claimed&&message==null&&DateTimeOffset.TryParse(mail.claimedAt,out claimedTime))status+="\n"+claimedTime.ToOffset(TimeSpan.FromHours(9)).ToString("yyyy-MM-dd HH:mm")+" KST";
            Ui.Label(card,status,24,541,444,64,17,claimed?Ui.Mint:Ui.Ink);
            Ui.Button(card,claimed?"수령 완료":"선물 받기",24,624,278,55,()=>ClaimMailbox(WinterDelivery.MailId),Ui.Mint,ready,20);
            Ui.Button(card,"모두 받기",316,624,152,55,()=>ClaimMailbox("all"),Ui.Raised,ready,18);
            if(claimed&&WinterDelivery.Owned(State))
                Ui.Button(card,"눈꽃 수호기를 목표로 · 출격 준비",24,699,444,51,()=>SetRobotGoal(WinterDelivery.Robot),Ui.Mint,true,18);
            else
                Ui.Button(card,!Online||!cloudReady||cloud.Pending!=null?"계정 · 연결 및 동기화":"우편 새로고침",24,699,444,51,()=>{if(!Online||!cloudReady||cloud.Pending!=null)AccountPanel();else StartCoroutine(RefreshMailbox());},Ui.Raised,true,18);
            Ui.Button(card,"업데이트 공지",24,774,444,43,NoticePanel,Ui.Raised,true,17);
        }
        void ClaimMailbox(string id)
        {
            if(networkBusy||adBusy)return;
            if(UpdateBlocksPlay){ShowUpdatePanel();return;}
            if(!Online||!cloudReady||cloud.Pending!=null||!MailboxFresh){RenderMailbox();return;}
            StartCoroutine(SubmitCloud(new GameCommand("mail_claim",id),reply=>
            {
                RefreshWallet();RenderMailbox(reply.message);
                if(reply.success){Track("command","mail_claim");FeedbackSound(CombatSoundBank.Get(3));}
            }));
        }
    }
}

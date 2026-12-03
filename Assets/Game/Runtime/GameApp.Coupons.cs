using ScrapGuard.Core;
using UnityEngine;
using UnityEngine.UI;

namespace ScrapGuard
{
    public partial class GameApp
    {
        string couponDraft = "";

        void CouponPanel() { RenderCouponPanel(); }
        void RenderCouponPanel(string message = null, bool received = false)
        {
            if (networkBusy || adBusy) return;
            var card = Dialog("쿠폰 등록", "같은 캠페인의 보상은 서버 계정당 한 번만 받아요.", 830);
            CharacterArt.Draw(card,24,132,126,170,HeroCatalog.Rivet,0);
            Ui.Label(card,"자력 회수원 리벳",166,138,300,36,22,Ui.Mint);
            Ui.Label(card,"고철을 당겨 모으는 새 대원\n홍보 쿠폰으로 영구 해금",166,183,300,68,17,Ui.Ink);
            Ui.Label(card,"영상·커뮤니티의 코드를 입력하세요.\n같은 캠페인의 채널 쿠폰은 중복되지 않아요.",24,300,444,60,16,Ui.Muted);
            var input = Ui.Input(card, couponDraft, "쿠폰 코드 입력", 24, 374, 444, 64);
            input.keyboardType = TouchScreenKeyboardType.ASCIICapable;
            input.onValueChanged.AddListener(value => couponDraft = value);
            bool pending = Online && cloud.Pending != null;
            bool activeRun = !string.IsNullOrEmpty(State.activeRun);
            bool ready = Online && cloudReady && !pending && !activeRun;
            Ui.Button(card, "쿠폰 보상 받기", 24, 442, 444, 55, () => RedeemCoupon(input.text), Ui.Mint, ready && !received, 20);
            if (message == null)
                message = !Online ? "쿠폰은 서버 계정에서만 등록할 수 있어요." :
                    !cloudReady || pending ? "미확인 요청이나 연결 상태를 먼저 동기화해 주세요." :
                    activeRun ? "진행 중인 작전을 마친 뒤 쿠폰을 등록해 주세요." :
                    "영문 대소문자는 구분하지 않아요. 보상은 등록 즉시 지급돼요.";
            Ui.Label(card, message, 24, 511, 444, 100, 18, received ? Ui.Mint : Ui.Ink);
            if (!Online || !cloudReady || pending)
                Ui.Button(card, "계정 · 서버 연결", 24, 625, 444, 54, AccountPanel, Ui.Raised, true, 18);
            else if (received)
            {
                if(State.heroes[HeroCatalog.Rivet].unlocked)
                    Ui.Button(card,"리벳으로 출격 준비",24,625,444,54,()=>Change(new GameCommand("hero_select"){hero=HeroCatalog.Rivet},()=>Show("home")),Ui.Mint,true,18);
                else Ui.Button(card, "받은 재료로 강화하기", 24, 625, 444, 54, () => Show("growth"), Ui.Mint, true, 18);
            }
            Ui.Label(card, "중복 지급 방지와 채널별 사용 집계를 위해\n쿠폰·캠페인·사용 시각을 계정에 기록해요.\n같은 계정을 복구하면 수령 기록도 유지돼요.",
                24, 700, 444, 104, 15, Ui.Muted);
        }

        void RedeemCoupon(string input)
        {
            if (networkBusy || adBusy) return;
            if (UpdateBlocksPlay) { ShowUpdatePanel(); return; }
            if (!Online || !cloudReady || cloud.Pending != null) { RenderCouponPanel(); return; }
            if (!CouponRules.TryNormalize(input, out string code))
            {
                RenderCouponPanel("쿠폰은 영문과 숫자 4~24자로 입력해 주세요."); return;
            }
            couponDraft = code;
            StartCoroutine(SubmitCloud(new GameCommand("coupon_redeem") { value = code }, reply =>
            {
                RefreshWallet();
                if (reply.success) couponDraft = "";
                RenderCouponPanel(reply.message, reply.success);
            }));
        }
    }
}

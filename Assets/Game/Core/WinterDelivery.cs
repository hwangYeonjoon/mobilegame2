using System;
using System.Collections.Generic;
namespace ScrapGuard.Core
{
    [Serializable] public sealed class GameNotice
    {
        public string id, title, body, mailId;
    }
    [Serializable] public sealed class GameMail
    {
        public string id, title, body, expiresAt, claimedAt;
        public int robot, gold, parts;
        public bool claimable;
    }
    [Serializable] public sealed class MailboxSnapshot
    {
        public string serverTime;
        public List<GameNotice> notices=new List<GameNotice>();
        public List<GameMail> mails=new List<GameMail>();
    }
    public static class WinterDelivery
    {
        public const int Robot=11;
        public const string Blueprint="robot_snowflower_blueprint", MailId="winter-2026-snowflower", NoticeId="winter-2026-v1";
        public static readonly DateTimeOffset Starts=new DateTimeOffset(2026,12,22,0,0,0,TimeSpan.FromHours(9));
        public static readonly DateTimeOffset Ends=new DateTimeOffset(2027,1,12,0,0,0,TimeSpan.FromHours(9));
        public static bool Open(DateTimeOffset now){return now>=Starts&&now<Ends;}
        public static bool Owned(GameState state){return state.ownedCosmetics!=null&&state.ownedCosmetics.Contains(Blueprint);}
        public static bool DesignOwned(GameState state,int id)
        {return RobotAssembly.Valid(id)&&(id!=RobotSeason.Seeker||RobotSeason.HasBlueprint(state))&&(id!=Robot||Owned(state));}
        public static GameNotice Notice()
        {
            return new GameNotice{id=NoticeId,title="크리스마스 · 눈꽃 수호기 도착",mailId=MailId,
                body="전투의 타격·파괴·로봇 공격 소리와 이펙트를 개선했어요.\n\n크리스마스 선물로 눈꽃 수호기를 준비했어요. 냉기 충격파로 주변 적을 늦추는 새로운 로봇이에요.\n\n우편함에서 서버 계정당 한 번 수령하세요. 받은 설계는 영구 보유하며, 전투 부품으로 조립해 탑승할 수 있어요.\n\n수령 마감: 2027년 1월 11일 23:59 (한국 시간)\n공지와 우편함은 홈에서 언제든 다시 열 수 있어요."};
        }
        public static GameMail Gift(DateTimeOffset now,string claimedAt=null)
        {
            return new GameMail{id=MailId,title="크리스마스 로봇 선물",body="함께해 주셔서 고마워요!\n눈꽃 수호기 설계를 영구 해금해 드려요.",robot=Robot,gold=500,parts=5,
                expiresAt=Ends.ToString("O"),claimedAt=claimedAt,claimable=Open(now)&&string.IsNullOrEmpty(claimedAt)};
        }
    }
    public sealed partial class Combat
    {
        public readonly bool SnowflowerUnlocked;
        void FireSnowflower(float quality)
        {
            const float radius=160;
            foreach(var enemy in Enemies)
            {
                if(enemy.hp<=0||V2.Distance(enemy.position,Position)>=radius)continue;
                Hit(enemy,Damage*2.8f*quality,true);
                // Control trades raw damage for space; bosses keep their attack cadence.
                if(!enemy.core&&!enemy.finalBoss)enemy.slowTime=Math.Max(enemy.slowTime,1.2f);
            }
            Effects.Add(new BattleEffect{position=Position,kind=12,radius=radius,robot=true});
        }
    }
}

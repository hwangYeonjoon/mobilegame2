using Microsoft.Data.Sqlite;
using ScrapGuard.Core;
namespace ScrapGuard.Server;
public sealed partial class GameRepository
{
    void InitializeMailbox(SqliteConnection db)
    {
        Execute(db,null,"""
            CREATE TABLE IF NOT EXISTS mail_claims(
              owner TEXT NOT NULL REFERENCES accounts(id) ON DELETE CASCADE,
              mail TEXT NOT NULL, robot INTEGER NOT NULL, gold INTEGER NOT NULL, parts INTEGER NOT NULL,
              created TEXT NOT NULL, PRIMARY KEY(owner,mail));
            """);
    }
    MailboxSnapshot Inbox(string owner)
    {
        var now=clock();var box=new MailboxSnapshot{serverTime=now.ToString("O")};
        if(now<WinterDelivery.Starts)return box;
        box.notices.Add(WinterDelivery.Notice());
        using var db=Open();
        using var query=Sql(db,null,"SELECT created FROM mail_claims WHERE owner=$owner AND mail=$mail",("$owner",owner),("$mail",WinterDelivery.MailId));
        box.mails.Add(WinterDelivery.Gift(now,query.ExecuteScalar() as string));
        return box;
    }
    // Apply's transaction commits the receipt, permanent entitlement, wallet and request journal together.
    CommandResult ClaimMail(SqliteConnection db,SqliteTransaction tx,Account account,string id)
    {
        if(id!=WinterDelivery.MailId&&id!="all")return CommandResult.Fail("우편을 찾을 수 없어요.");
        if(!string.IsNullOrEmpty(account.State.activeRun))return CommandResult.Fail("진행 중인 작전을 마친 뒤 우편을 받아 주세요.");
        using(var previous=Sql(db,tx,"SELECT 1 FROM mail_claims WHERE owner=$owner AND mail=$mail",("$owner",account.Id),("$mail",WinterDelivery.MailId)))
            if(previous.ExecuteScalar()!=null)return CommandResult.Fail("이미 받은 우편이에요. 수령 기록을 확인해 주세요.");
        var now=clock();
        if(!WinterDelivery.Open(now))return CommandResult.Fail("우편 수령 기간이 아니에요.");
        var gift=WinterDelivery.Gift(now);
        if(account.State.gold>int.MaxValue-gift.gold||account.State.parts>int.MaxValue-gift.parts)
            return CommandResult.Fail("보유 재료를 사용한 뒤 우편을 받아 주세요.");
        Execute(db,tx,"INSERT INTO mail_claims VALUES($owner,$mail,$robot,$gold,$parts,$now)",
            ("$owner",account.Id),("$mail",gift.id),("$robot",gift.robot),("$gold",gift.gold),("$parts",gift.parts),("$now",now.ToString("O")));
        account.State.gold+=gift.gold;account.State.parts+=gift.parts;
        if(account.State.ownedCosmetics==null)account.State.ownedCosmetics=new List<string>();
        if(!WinterDelivery.Owned(account.State))account.State.ownedCosmetics.Add(WinterDelivery.Blueprint);
        return CommandResult.Ok("눈꽃 수호기 영구 해금 · 골드 500 · 공용 부품 5 수령 완료!");
    }
}

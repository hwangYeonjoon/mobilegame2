using System.Security.Cryptography;
using Microsoft.Data.Sqlite;
using ScrapGuard.Core;
using ScrapGuard.Server;
static class MailboxChecks
{
    public static void Run(string folder,Action<bool,string> check)
    {
        var now=WinterDelivery.Starts.AddSeconds(-1);string path=Path.Combine(folder,"mailbox.db");
        var repo=new GameRepository(path,()=>now);
        string Key()=>Convert.ToBase64String(RandomNumberGenerator.GetBytes(32)).TrimEnd('=').Replace('+','-').Replace('/','_');
        string a=Key(),b=Key(),c=Key();var initial=repo.Register(a);repo.Register(b);repo.Register(c);
        GameCommand Claim(string token,string id=WinterDelivery.MailId)=>new("mail_claim",id){revision=repo.Bootstrap(token).revision};
        void Fails(Action action,int status,string label)
        {try{action();throw new Exception("Expected failure: "+label);}catch(ApiFault e){check(e.Status==status,label);}}
        long Count(string sql)
        {using var db=new SqliteConnection("Data Source="+path);db.Open();using var q=db.CreateCommand();q.CommandText=sql;return (long)q.ExecuteScalar();}
        check(initial.mailbox.mails.Count==0&&initial.mailbox.notices.Count==0,"winter mail hidden before server start");
        Fails(()=>repo.Apply(a,Claim(a)),400,"cannot claim before start");now=WinterDelivery.Starts;
        check(repo.Bootstrap(a).mailbox.mails.Single().claimable,"gift opens at exact server boundary");
        Fails(()=>repo.Apply(a,Claim(a,"unknown")),400,"unknown mail rejected");
        Fails(()=>repo.Apply(a,Claim(a,new string('x',1000))),400,"arbitrary mail id cannot choose entitlement");
        var start=new GameCommand("battle_start"){stage=0,revision=repo.Bootstrap(a).revision};repo.Apply(a,start);
        Fails(()=>repo.Apply(a,Claim(a)),400,"cannot change ownership during active replay snapshot");
        repo.Apply(a,new GameCommand("battle_cancel"){revision=repo.Bootstrap(a).revision});
        var claim=Claim(a);claim.count=int.MaxValue;claim.hero=999;claim.value="robot_style_storm";
        var result=repo.Apply(a,claim);var retry=repo.Apply(a,claim);
        check(result.state.gold==initial.state.gold+500&&result.state.parts==initial.state.parts+5&&result.state.gems==initial.state.gems,"mail uses server rewards, not client quantities");
        check(WinterDelivery.Owned(result.state)&&result.state.ownedCosmetics.Count(x=>x==WinterDelivery.Blueprint)==1,"permanent robot entitlement granted once");
        check(retry.revision==result.revision&&retry.state.gold==result.state.gold,"lost response retries same receipt without duplicate reward");
        check(!result.mailbox.mails.Single().claimable&&!string.IsNullOrEmpty(result.mailbox.mails.Single().claimedAt),"claimed receipt returned with account state");
        Fails(()=>repo.Apply(a,Claim(a)),400,"fresh request cannot reclaim gift");
        Fails(()=>repo.Apply(a,Claim(a,"all")),400,"claim-all cannot bypass individual claim");
        repo=new GameRepository(path,()=>now);check(WinterDelivery.Owned(repo.Bootstrap(a).state),"restart retains robot");
        repo.LinkGoogle(a,"winter-google");string recovery=Key();repo.RecoverGoogle("winter-google",recovery);
        Fails(()=>repo.Apply(recovery,Claim(recovery)),400,"same account restored to another device keeps receipt");
        check(Count("SELECT COUNT(*) FROM mail_claims")==1&&Count("SELECT COUNT(*) FROM ledger WHERE type='mail_claim'")==2,"receipt and both wallet ledger entries committed together");
        var one=Claim(b);var two=Claim(b,"all");var secondRepo=new GameRepository(path,()=>now);
        int successes=0,conflicts=0;
        Task.WaitAll(Task.Run(()=>{try{repo.Apply(b,one);Interlocked.Increment(ref successes);}catch(ApiFault e){if(e.Status==409)Interlocked.Increment(ref conflicts);else throw;}}),
            Task.Run(()=>{try{secondRepo.Apply(b,two);Interlocked.Increment(ref successes);}catch(ApiFault e){if(e.Status==409)Interlocked.Increment(ref conflicts);else throw;}}));
        check(successes==1&&conflicts==1&&Count("SELECT COUNT(*) FROM mail_claims")==2,"two server instances atomically grant one concurrent gift");
        now=WinterDelivery.Ends.AddTicks(-1);check(repo.Bootstrap(c).mailbox.mails.Single().claimable,"claimable until exclusive expiry");
        now=WinterDelivery.Ends;Fails(()=>repo.Apply(c,Claim(c)),400,"server expiry blocks stale client button");
        check(!repo.Bootstrap(c).mailbox.mails.Single().claimable&&repo.Bootstrap(c).state.gold==initial.state.gold,"expired mail does not mutate wallet");
        check(WinterDelivery.Owned(repo.Bootstrap(recovery).state)&&repo.Bootstrap(recovery).mailbox.mails.Single().claimedAt!=null,"robot and receipt survive event end");
        check(repo.Apply(recovery,claim).success,"retry of committed request remains idempotent after expiry");
    }
}

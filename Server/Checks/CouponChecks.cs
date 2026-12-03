using System.Security.Cryptography;
using System.Text.Json;
using Microsoft.Data.Sqlite;
using ScrapGuard.Core;
using ScrapGuard.Server;

static class CouponChecks
{
    public static void Run(string folder, Action<bool, string> check)
    {
        var now = new DateTimeOffset(2026, 12, 3, 0, 0, 0, TimeSpan.Zero);
        string path = Path.Combine(folder, "coupons.db");
        var repo = new GameRepository(path, () => now);
        string Key() => Convert.ToBase64String(RandomNumberGenerator.GetBytes(32)).TrimEnd('=').Replace('+', '-').Replace('/', '_');
        string a = Key(), b = Key();
        var original = repo.Register(a); repo.Register(b);
        GameCommand Request(string token, string code) => new("coupon_redeem") { value = code, revision = repo.Bootstrap(token).revision };
        void Fails(Action action, int status, string label)
        { try { action(); throw new Exception("Expected failure: " + label); } catch (ApiFault ex) { check(ex.Status == status, label); } }
        long Count(string sql)
        {
            using var db = new SqliteConnection("Data Source=" + path); db.Open();
            using var query = db.CreateCommand(); query.CommandText = sql; return (long)query.ExecuteScalar();
        }
        void Execute(string sql)
        {
            using var db = new SqliteConnection("Data Source=" + path); db.Open();
            using var query = db.CreateCommand(); query.CommandText = sql; query.ExecuteNonQuery();
        }
        CouponCampaignChange Campaign(string id, string code) => new(Guid.NewGuid().ToString("N"), "test", "coupon integration check",
            id, now.AddHours(-1).ToString("O"), now.AddDays(30).ToString("O"), false, 500, 5,
            new[] { new CouponCode(code, "youtube"), new CouponCode(code + "TT", "tiktok") });
        var campaign = Campaign("social-welcome-v1", "SGYT") with { Hero=HeroCatalog.Rivet };
        repo.ConfigureCoupon(campaign); repo.ConfigureCoupon(campaign);
        check(Count("SELECT COUNT(*) FROM coupon_campaigns") == 1 && Count("SELECT COUNT(*) FROM operator_audit WHERE action='coupon_configure'") == 1, "coupon configuration retry is idempotent");
        Fails(() => repo.ConfigureCoupon(campaign with { Gold = 600 }), 409, "operator request id cannot change payload");
        Fails(() => repo.ConfigureCoupon(campaign with { RequestId = Guid.NewGuid().ToString("N"), Parts = 6 }), 409, "campaign reward cannot be silently changed");
        Fails(() => repo.ConfigureCoupon(Campaign("other-campaign", "SGYT")), 409, "channel code cannot be reassigned to a fresh campaign");
        Fails(() => repo.ConfigureCoupon(Campaign("bad-time", "BADT") with { Ends = "2026-12-04T00:00:00" }), 400, "coupon expiration requires timezone");
        Fails(() => repo.Apply(a, Request(a, "UNKNOWN")), 400, "unknown coupon rejected");
        Fails(() => repo.Apply(a, Request(a, "SG YT")), 400, "malformed coupon rejected");
        Fails(() => repo.Apply(a, Request(a, new string('A', 1000))), 400, "oversized coupon rejected");
        check(Count("SELECT COUNT(*) FROM coupon_redemptions") == 0 && repo.Bootstrap(a).state.gold == original.state.gold, "invalid coupon does not consume a claim or grant currency");
        var request = Request(a, "  sgyt  "); request.count = int.MaxValue; request.stage = 999; request.enabled = true;
        var granted = repo.Apply(a, request);
        check(granted.state.heroes[HeroCatalog.Rivet].unlocked&&granted.state.selectedHero==0,"coupon permanently unlocks Rivet without forcing selection");
        check(repo.Bootstrap(a).state.heroes[HeroCatalog.Rivet].level==1,"new coupon hero starts at level one");
        check(granted.state.gold == original.state.gold + 500 && granted.state.parts == original.state.parts + 5 && granted.state.gems == original.state.gems,
            "coupon grants only server-configured gold and parts despite forged client quantities");
        var retry = repo.Apply(a, request);
        check(retry.success && retry.state.gold == granted.state.gold && retry.revision == granted.revision, "lost response retry returns success without a second reward");
        Fails(() => repo.Apply(a, Request(a, "SGYT")), 400, "new request cannot reuse the same code");
        Fails(() => repo.Apply(a, Request(a, "SGYTTT")), 400, "another channel in the same campaign cannot grant again");
        repo = new GameRepository(path, () => now);
        Fails(() => repo.Apply(a, Request(a, "SGYT")), 400, "server restart preserves campaign receipt");
        repo.LinkGoogle(a, "coupon-google-subject");
        string recovered = Key(); repo.RecoverGoogle("coupon-google-subject", recovered);
        check(repo.Bootstrap(recovered).state.heroes[HeroCatalog.Rivet].unlocked,"account recovery preserves coupon character ownership");
        Fails(() => repo.Apply(recovered, Request(recovered, "SGYTTT")), 400, "recovered account on another device retains its claim");
        check(Count("SELECT COUNT(*) FROM coupon_redemptions") == 1 && Count("SELECT COUNT(*) FROM ledger WHERE type='coupon_redeem'") == 2, "one receipt and exactly two currency ledger entries");
        repo.Apply(b, Request(b, "SGYTTT"));
        using (var report = JsonDocument.Parse(JsonSerializer.Serialize(repo.CouponReport(), GameRepository.Json)))
        {
            var channels = report.RootElement.GetProperty("channels").EnumerateArray().ToArray();
            check(channels.Single(c => c.GetProperty("channel").GetString() == "youtube").GetProperty("redemptions").GetInt32() == 1 &&
                channels.Single(c => c.GetProperty("channel").GetString() == "tiktok").GetProperty("redemptions").GetInt32() == 1, "report attributes each account to its redeemed channel");
        }
        // Lifecycle failures do not permanently consume the campaign.
        var timed = Campaign("timed-campaign", "TIME") with { Starts = now.AddHours(1).ToString("O"), Ends = now.AddHours(2).ToString("O") };
        repo.ConfigureCoupon(timed);
        Fails(() => repo.Apply(b, Request(b, "TIME")), 400, "future coupon is unavailable");
        now = now.AddHours(1);
        repo.ConfigureCoupon(timed with { RequestId = Guid.NewGuid().ToString("N"), Paused = true });
        Fails(() => repo.Apply(b, Request(b, "TIME")), 400, "paused campaign rejects redemption");
        repo.ConfigureCoupon(timed with { RequestId = Guid.NewGuid().ToString("N") });
        check(repo.Apply(b, Request(b, "TIME")).success, "start boundary is inclusive and pause did not consume claim");
        now = now.AddHours(1);
        Fails(() => repo.Apply(recovered, Request(recovered, "TIME")), 400, "end boundary is exclusive");
        string fresh=Key();repo.Register(fresh);
        var rollback = Campaign("rollback-campaign", "ROLL") with { Hero=HeroCatalog.Rivet }; repo.ConfigureCoupon(rollback);
        int before = repo.Bootstrap(b).state.gold;
        Execute("CREATE TRIGGER fail_coupon_ledger BEFORE INSERT ON ledger WHEN NEW.type='coupon_redeem' BEGIN SELECT RAISE(ABORT,'fixture failure'); END");
        try { repo.Apply(b, Request(b, "ROLL")); throw new Exception("Expected storage failure"); }
        catch (SqliteException) { check(repo.Bootstrap(b).state.gold == before && Count("SELECT COUNT(*) FROM coupon_redemptions WHERE campaign='rollback-campaign'") == 0, "receipt and wallet roll back if ledger persistence fails"); }
        try { repo.Apply(fresh, Request(fresh, "ROLL")); throw new Exception("Expected storage failure"); }
        catch (SqliteException) { check(!repo.Bootstrap(fresh).state.heroes[HeroCatalog.Rivet].unlocked,"character ownership rolls back with failed reward persistence"); }
        Execute("DROP TRIGGER fail_coupon_ledger");
        check(repo.Apply(b, Request(b, "ROLL")).success, "storage failure leaves campaign redeemable");
        check(Count("SELECT COUNT(*) FROM coupon_redemptions WHERE campaign='rollback-campaign' AND hero_granted=1")==0,"already-owned character does not grant a second ownership or replacement premium currency");
        var concurrent = Campaign("concurrent-campaign", "RACE"); repo.ConfigureCoupon(concurrent);
        var otherRepo = new GameRepository(path, () => now);
        var first = Request(b, "RACE"); var second = Request(b, "RACETT");
        int success = 0;
        Parallel.Invoke(() => Attempt(repo, first), () => Attempt(otherRepo, second));
        void Attempt(GameRepository target, GameCommand command)
        { try { if (target.Apply(b, command).success) Interlocked.Increment(ref success); } catch (ApiFault e) when (e.Status == 400 || e.Status == 409) { } }
        check(success == 1 && Count("SELECT COUNT(*) FROM coupon_redemptions WHERE campaign='concurrent-campaign'") == 1, "two repository instances racing across channels grant once");
        var overflow = Campaign("overflow-campaign", "OVER"); repo.ConfigureCoupon(overflow);
        Execute("UPDATE accounts SET state=json_set(state,'$.gold',2147483647) WHERE id='" + repo.Bootstrap(b).playerId + "'");
        Fails(() => repo.Apply(b, Request(b, "OVER")), 400, "wallet overflow is rejected without consuming coupon");
        check(Count("SELECT COUNT(*) FROM coupon_redemptions WHERE campaign='overflow-campaign'") == 0, "overflow creates no claim");
        var active = Campaign("active-campaign", "ACTV"); repo.ConfigureCoupon(active);
        repo.Apply(recovered, new GameCommand("battle_start") { stage = 0, revision = repo.Bootstrap(recovered).revision });
        Fails(() => repo.Apply(recovered, Request(recovered, "ACTV")), 400, "coupon cannot mutate wallet during an active replay");
        repo.Apply(recovered, new GameCommand("battle_cancel") { revision = repo.Bootstrap(recovered).revision });
        check(repo.Apply(recovered, Request(recovered, "ACTV")).success, "ending the run leaves the coupon available");
        Execute("UPDATE accounts SET state=json_set(state,'$.testProgress',1) WHERE id='" + repo.Bootstrap(b).playerId + "'");
        using (var report = JsonDocument.Parse(JsonSerializer.Serialize(repo.CouponReport(), GameRepository.Json)))
            check(report.RootElement.GetProperty("channels").EnumerateArray().Where(c => c.GetProperty("campaign").GetString() == "social-welcome-v1")
                .Sum(c => c.GetProperty("redemptions").GetInt32()) == 1, "coupon report excludes test accounts by default");
        using (var report = JsonDocument.Parse(JsonSerializer.Serialize(repo.CouponReport(true), GameRepository.Json)))
            check(report.RootElement.GetProperty("channels").EnumerateArray().Where(c => c.GetProperty("campaign").GetString() == "social-welcome-v1")
                .Sum(c => c.GetProperty("redemptions").GetInt32()) == 2, "coupon report can explicitly include test accounts");
        var offline = new Economy(GameState.New(), () => now); int offlineGold = offline.State.gold;
        check(!CommandDispatcher.Apply(offline, new GameCommand("coupon_redeem") { value = "SGYT" }, true).Success && offline.State.gold == offlineGold, "local and development accounts cannot mint coupon rewards");
        repo.Delete(recovered);
        check(Count("SELECT COUNT(*) FROM coupon_redemptions WHERE campaign='social-welcome-v1'") == 1, "account deletion removes its coupon records");
    }
}

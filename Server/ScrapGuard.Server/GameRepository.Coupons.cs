using System.Globalization;
using System.Text.RegularExpressions;
using Microsoft.Data.Sqlite;
using ScrapGuard.Core;

namespace ScrapGuard.Server;

public sealed record CouponCode(string Code, string Channel);
public sealed record CouponCampaignChange(string RequestId, string Operator, string Reason,
    string Campaign, string Starts, string Ends, bool Paused, int Gold, int Parts, CouponCode[] Codes, int Hero = -1);

public sealed partial class GameRepository
{
    void InitializeCoupons(SqliteConnection db)
    {
        Execute(db, null, """
            CREATE TABLE IF NOT EXISTS coupon_campaigns(
              id TEXT PRIMARY KEY, starts TEXT, ends TEXT, paused INTEGER NOT NULL,
              gold INTEGER NOT NULL CHECK(gold>=0), parts INTEGER NOT NULL CHECK(parts>=0), hero INTEGER NOT NULL DEFAULT -1);
            CREATE TABLE IF NOT EXISTS coupon_codes(
              code TEXT PRIMARY KEY, campaign TEXT NOT NULL REFERENCES coupon_campaigns(id), channel TEXT NOT NULL);
            CREATE TABLE IF NOT EXISTS coupon_redemptions(
              owner TEXT NOT NULL REFERENCES accounts(id) ON DELETE CASCADE,
              campaign TEXT NOT NULL REFERENCES coupon_campaigns(id), code TEXT NOT NULL REFERENCES coupon_codes(code),
              channel TEXT NOT NULL, gold INTEGER NOT NULL, parts INTEGER NOT NULL, created TEXT NOT NULL,
              hero INTEGER NOT NULL DEFAULT -1, hero_granted INTEGER NOT NULL DEFAULT 0,
              PRIMARY KEY(owner,campaign));
            """);
        void Column(string table,string name,string definition)
        {
            var columns=ReadRows(db,"PRAGMA table_info("+table+")");
            if(!columns.Any(c=>(string)c["name"]==name))Execute(db,null,"ALTER TABLE "+table+" ADD COLUMN "+name+" "+definition);
        }
        Column("coupon_campaigns","hero","INTEGER NOT NULL DEFAULT -1");
        Column("coupon_redemptions","hero","INTEGER NOT NULL DEFAULT -1");
        Column("coupon_redemptions","hero_granted","INTEGER NOT NULL DEFAULT 0");
    }

    // Called inside Apply's transaction: receipt, wallet, request journal and ledger commit together.
    CommandResult RedeemCoupon(SqliteConnection db, SqliteTransaction tx, Account account, string input)
    {
        if (!CouponRules.TryNormalize(input, out string code))
            return CommandResult.Fail("쿠폰은 영문과 숫자 4~24자로 입력해 주세요.");
        if (!string.IsNullOrEmpty(account.State.activeRun))
            return CommandResult.Fail("진행 중인 작전을 마친 뒤 쿠폰을 등록해 주세요.");
        string campaign, channel, starts, ends;
        int gold, parts, hero;
        bool paused;
        using (var query = Sql(db, tx, """
            SELECT c.campaign,c.channel,p.starts,p.ends,p.paused,p.gold,p.parts,p.hero
            FROM coupon_codes c JOIN coupon_campaigns p ON p.id=c.campaign WHERE c.code=$code
            """, ("$code", code)))
        using (var reader = query.ExecuteReader())
        {
            if (!reader.Read()) return CommandResult.Fail("등록되지 않은 쿠폰이에요. 코드를 확인해 주세요.");
            campaign = reader.GetString(0); channel = reader.GetString(1);
            starts = reader.IsDBNull(2) ? null : reader.GetString(2);
            ends = reader.IsDBNull(3) ? null : reader.GetString(3);
            paused = reader.GetInt32(4) != 0; gold = reader.GetInt32(5); parts = reader.GetInt32(6);
            hero = reader.GetInt32(7);
        }
        using (var used = Sql(db, tx, "SELECT 1 FROM coupon_redemptions WHERE owner=$owner AND campaign=$campaign",
            ("$owner", account.Id), ("$campaign", campaign)))
            if (used.ExecuteScalar() != null)
                return CommandResult.Fail("이미 이 캠페인의 보상을 받았어요. 다른 채널의 쿠폰도 중복 사용할 수 없어요.");
        var now = clock();
        if (paused) return CommandResult.Fail("현재 사용이 중지된 쿠폰이에요.");
        if (starts != null && now < DateTimeOffset.Parse(starts, CultureInfo.InvariantCulture))
            return CommandResult.Fail("아직 쿠폰 사용 기간이 시작되지 않았어요.");
        if (ends != null && now >= DateTimeOffset.Parse(ends, CultureInfo.InvariantCulture))
            return CommandResult.Fail("사용 기간이 지난 쿠폰이에요.");
        if (account.State.gold > int.MaxValue - gold || account.State.parts > int.MaxValue - parts)
            return CommandResult.Fail("보유 재료를 사용한 뒤 쿠폰을 다시 등록해 주세요.");
        bool heroGranted=hero==HeroCatalog.Rivet && !account.State.heroes[hero].unlocked;
        Execute(db, tx, """
            INSERT INTO coupon_redemptions(owner,campaign,code,channel,gold,parts,created,hero,hero_granted)
            VALUES($owner,$campaign,$code,$channel,$gold,$parts,$now,$hero,$granted)
            """, ("$owner", account.Id), ("$campaign", campaign), ("$code", code), ("$channel", channel),
            ("$gold", gold), ("$parts", parts), ("$now", now.ToUniversalTime().ToString("O")),("$hero",hero),("$granted",heroGranted?1:0));
        account.State.gold += gold; account.State.parts += parts;
        if(heroGranted)account.State.heroes[hero].unlocked=true;
        string heroMessage=hero==HeroCatalog.Rivet ? heroGranted ? "자력 회수원 리벳이 합류했어요!\n" : "리벳은 이미 보유 중이에요. 재료 보상을 받았어요.\n" : "";
        return CommandResult.Ok(heroMessage+"쿠폰 보상 지급 완료 · 골드 " + gold + " · 부품 " + parts);
    }

    // Local operations CLI only. No public endpoint accepts campaign/reward configuration.
    public object ConfigureCoupon(CouponCampaignChange change)
    {
        if (change == null || !Regex.IsMatch(change.RequestId ?? "", "^[a-f0-9]{32}$") ||
            string.IsNullOrWhiteSpace(change.Operator) || change.Operator.Length > 80 ||
            string.IsNullOrWhiteSpace(change.Reason) || change.Reason.Length > 500 ||
            !Regex.IsMatch(change.Campaign ?? "", "^[a-z0-9][a-z0-9_-]{2,63}$") ||
            change.Gold < 0 || change.Gold > 10000 || change.Parts < 0 || change.Parts > 100 ||
            (change.Hero != -1 && change.Hero != HeroCatalog.Rivet) ||
            (change.Gold + change.Parts == 0 && change.Hero == -1) || change.Codes == null || change.Codes.Length < 1 || change.Codes.Length > 20)
            throw new ApiFault(400, "쿠폰 운영자·사유·캠페인·보상 구성을 확인하세요.");
        var codes = new List<CouponCode>();
        foreach (var entry in change.Codes)
        {
            if (entry == null || !CouponRules.TryNormalize(entry.Code, out string code) ||
                !Regex.IsMatch(entry.Channel ?? "", "^[a-z][a-z0-9_-]{1,31}$") || codes.Any(c => c.Code == code))
                throw new ApiFault(400, "쿠폰 코드와 채널 구성을 확인하세요.");
            codes.Add(new CouponCode(code, entry.Channel));
        }
        string Time(string value)
        {
            if (string.IsNullOrEmpty(value)) return null;
            if (!Regex.IsMatch(value, @"(Z|[+-]\d{2}:\d{2})$") ||
                !DateTimeOffset.TryParse(value, CultureInfo.InvariantCulture, DateTimeStyles.None, out var parsed))
                throw new ApiFault(400, "시간대가 있는 ISO 날짜가 필요해요.");
            return parsed.ToUniversalTime().ToString("O");
        }
        string starts = Time(change.Starts), ends = Time(change.Ends);
        if (starts != null && ends != null && string.CompareOrdinal(starts, ends) >= 0)
            throw new ApiFault(400, "종료는 시작 이후여야 해요.");
        string hash = Hash(Encode(change));
        lock (gate)
        {
            using var db = Open(); using var tx = db.BeginTransaction();
            using (var previous = Sql(db, tx, "SELECT payload_hash FROM operator_audit WHERE request_id=$id", ("$id", change.RequestId)))
            {
                if (previous.ExecuteScalar() is string digest)
                {
                    if (digest != hash) throw new ApiFault(409, "운영 요청 ID가 충돌했어요.");
                    return new { success = true, duplicate = true };
                }
            }
            bool exists;
            using (var query = Sql(db, tx, "SELECT gold,parts,hero FROM coupon_campaigns WHERE id=$id", ("$id", change.Campaign)))
            using (var reader = query.ExecuteReader())
            {
                exists = reader.Read();
                if (exists && (reader.GetInt32(0) != change.Gold || reader.GetInt32(1) != change.Parts || reader.GetInt32(2) != change.Hero))
                    throw new ApiFault(409, "등록된 캠페인의 보상과 채널 코드는 변경할 수 없어요.");
            }
            if (exists)
            {
                var oldCodes = ReadRows(db, tx, "SELECT code,channel FROM coupon_codes WHERE campaign=$campaign", ("$campaign", change.Campaign));
                if (oldCodes.Count != codes.Count || oldCodes.Any(old => !codes.Any(c => c.Code == (string)old["code"] && c.Channel == (string)old["channel"])))
                    throw new ApiFault(409, "등록된 캠페인의 보상과 채널 코드는 변경할 수 없어요.");
            }
            foreach (var entry in codes)
            {
                using var query = Sql(db, tx, "SELECT campaign FROM coupon_codes WHERE code=$code", ("$code", entry.Code));
                if (query.ExecuteScalar() is string owner && owner != change.Campaign)
                    throw new ApiFault(409, "다른 캠페인에서 사용 중인 쿠폰 코드예요.");
            }
            Execute(db, tx, """
                INSERT INTO coupon_campaigns(id,starts,ends,paused,gold,parts,hero) VALUES($id,$starts,$ends,$paused,$gold,$parts,$hero)
                ON CONFLICT(id) DO UPDATE SET starts=$starts,ends=$ends,paused=$paused
                """, ("$id", change.Campaign), ("$starts", starts), ("$ends", ends), ("$paused", change.Paused ? 1 : 0),
                ("$gold", change.Gold), ("$parts", change.Parts),("$hero",change.Hero));
            foreach (var entry in codes)
                Execute(db, tx, "INSERT OR IGNORE INTO coupon_codes VALUES($code,$campaign,$channel)",
                    ("$code", entry.Code), ("$campaign", change.Campaign), ("$channel", entry.Channel));
            Execute(db, tx, """
                INSERT INTO operator_audit(request_id,actor,action,reason,payload_hash,created)
                VALUES($id,$actor,'coupon_configure',$reason,$hash,$now)
                """, ("$id", change.RequestId), ("$actor", change.Operator), ("$reason", change.Reason),
                ("$hash", hash), ("$now", clock().ToUniversalTime().ToString("O")));
            tx.Commit();
            return new { success = true, duplicate = false };
        }
    }

    public object CouponReport(bool includeTests = false)
    {
        using var db = Open(); using var tx = db.BeginTransaction(deferred: true);
        var campaigns = ReadRows(db, tx, "SELECT * FROM coupon_campaigns ORDER BY id");
        var channels = ReadRows(db, tx, """
            SELECT c.campaign,c.code,c.channel,COUNT(a.id) redemptions,
              COALESCE(SUM(CASE WHEN a.id IS NOT NULL THEN r.gold ELSE 0 END),0) goldGranted,
              COALESCE(SUM(CASE WHEN a.id IS NOT NULL THEN r.parts ELSE 0 END),0) partsGranted,
              COALESCE(SUM(CASE WHEN a.id IS NOT NULL THEN r.hero_granted ELSE 0 END),0) heroesUnlocked,
              MIN(CASE WHEN a.id IS NOT NULL THEN r.created END) firstRedeemed,
              MAX(CASE WHEN a.id IS NOT NULL THEN r.created END) lastRedeemed
            FROM coupon_codes c
            LEFT JOIN coupon_redemptions r ON r.code=c.code
            LEFT JOIN accounts a ON a.id=r.owner AND ($tests=1 OR COALESCE(json_extract(a.state,'$.testProgress'),0)=0)
            GROUP BY c.campaign,c.code,c.channel ORDER BY c.campaign,c.code
            """, ("$tests", includeTests ? 1 : 0));
        tx.Commit();
        return new { generatedAt = clock().ToUniversalTime().ToString("O"), includeTests, campaigns, channels,
            attribution = "Coupon redemption channel, not verified install source. Deleted accounts are excluded." };
    }
}

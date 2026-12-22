using NUnit.Framework;
using ScrapGuard.Core;
using UnityEngine;
namespace ScrapGuard.Tests
{
    public class WinterPresentationTests
    {
        [Test] public void WinterAssetsAndMailboxJson()
        {
            Assert.That(ArenaArt.Cell("RobotSnowflower-v1",1,1,0,0),Is.Not.Null);
            Assert.That(CombatSoundBank.Get(12),Is.Not.Null);Assert.That(CombatSoundBank.Get(13),Is.Not.Null);
            Assert.That(CombatSoundBank.Get(12).length,Is.InRange(.5f,.7f));Assert.That(CombatSoundBank.Get(13).length,Is.InRange(1f,1.3f));
            var box=new MailboxSnapshot{serverTime=WinterDelivery.Starts.ToString("O")};
            box.notices.Add(WinterDelivery.Notice());box.mails.Add(WinterDelivery.Gift(WinterDelivery.Starts,WinterDelivery.Starts.ToString("O")));
            var state=GameState.New();state.ownedCosmetics.Add(WinterDelivery.Blueprint);
            var copy=JsonUtility.FromJson<ServerReply>(JsonUtility.ToJson(new ServerReply{success=true,mailbox=box,state=state}));
            Assert.That(copy.mailbox.mails.Count,Is.EqualTo(1));Assert.That(copy.mailbox.mails[0].claimedAt,Is.EqualTo(box.serverTime));
            Assert.That(copy.mailbox.mails[0].claimable,Is.False);Assert.That(WinterDelivery.Owned(copy.state),Is.True);
            Assert.That(Localization.HasTranslation(copy.mailbox.notices[0].body),Is.True);
        }
    }
}

using System;
using System.IO;
using NUnit.Framework;
using ScrapGuard.Core;

namespace ScrapGuard.Tests
{
    public class CouponPresentationTests
    {
        [TestCase("{\"success\":false,\"message\":\"already claimed\",\"state\":null}")]
        [TestCase("{\"success\":false,\"message\":\"invalid coupon\"}")]
        public void ErrorOnlyServerReplyCannotReplaceCachedAccount(string body)
        {
            string folder=Path.Combine(Path.GetTempPath(),"coupon-parse-"+Guid.NewGuid().ToString("N"));
            var client=new CloudClient(folder);var reply=client.Parse(body,400);
            Assert.IsFalse(reply.success);Assert.IsNull(reply.state);Assert.IsNotEmpty(reply.message);
        }
        [Test] public void RivetArtAndMotionCoverAllExistingPaints()
        {
            for(int skin=0;skin<3;skin++)
            {
                Assert.IsNotNull(CharacterArt.Get(HeroCatalog.Rivet,skin));
                for(int frame=0;frame<6;frame++)Assert.IsNotNull(GuardianMotion.Frame(HeroCatalog.Rivet,skin,frame));
            }
        }
    }
}

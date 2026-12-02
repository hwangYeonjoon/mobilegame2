using NUnit.Framework;
using ScrapGuard.Core;
using UnityEngine;
using UnityEngine.UI;
namespace ScrapGuard.Tests
{
    public class SalvagePresentationTests
    {
        [Test] public void PickupsUseDistinctTransparentArtAndNeverMutateSimulation()
        {
            var root=new GameObject("pickup test",typeof(RectTransform));
            try
            {
                var visual=SalvagePickupView.Create(root.transform).GetComponent<SalvagePickupView>();
                var sprites=new System.Collections.Generic.HashSet<Sprite>();
                for(int kind=0;kind<5;kind++)
                {
                    var sprite=SalvageArt.Get(kind);Assert.That(sprite,Is.Not.Null);Assert.That(sprites.Add(sprite),Is.True);
                    var p=new Pickup{id=kind+1,part=kind>=2?kind-2:-1,heal=kind==1,xp=2,position=new V2(100,200)};
                    string before=JsonUtility.ToJson(p);
                    visual.Render(p,0,false);visual.Render(p,.2f,false);visual.Render(p,.5f,true);
                    Assert.That(JsonUtility.ToJson(p),Is.EqualTo(before));
                    Assert.That(System.Array.Exists(visual.GetComponentsInChildren<Image>(),x=>x.sprite==sprite),Is.True);
                }
                foreach(var g in root.GetComponentsInChildren<Graphic>())Assert.That(g.raycastTarget,Is.False);
            }
            finally{Object.DestroyImmediate(root);}
        }
        [Test] public void RobotSupportIsVisibleAndResetsWhenReturningToBaseRank()
        {
            var root=new GameObject("robot test",typeof(RectTransform));
            try
            {
                var view=RobotRigView.Draw(root.transform,0,0,180,1,1);
                for(int support=0;support<3;support++)
                {
                    view.SetDesign(support+1,1);
                    Assert.That(System.Array.Exists(view.GetComponentsInChildren<Image>(),i=>i.sprite==SalvageArt.Get(support+2)),Is.True);
                }
                view.SetDesign(3,0);
                Assert.That(System.Array.Exists(view.GetComponentsInChildren<Image>(),i=>i.sprite==SalvageArt.Get(4)),Is.False);
            }
            finally{Object.DestroyImmediate(root);}
        }
    }
}

using ScrapGuard.Core;
using UnityEngine;
namespace ScrapGuard
{
    public partial class GameApp
    {
        void ImpactRing(V2 position,float diameter,Color tint,float life,int spokes=0)
        {
            if(floating.Count>=visualBudget.FloatingLimit)return;
            var root=TakeEffect(0);root.sizeDelta=Vector2.one*diameter;root.anchoredPosition=new Vector2(position.x,-position.y);
            var ring=root.GetComponent<CombatRing>();tint.a=combat.FinalBossActive?.22f:.62f;ring.color=tint;ring.Thickness=.018f;ring.Spokes=spokes;ring.SetVerticesDirty();
            floating.Add(new FloatingEffect{root=root,life=life,total=life,pooledType=0,pulse=true,alpha=tint.a});
        }
        bool PresentRobotImpact(BattleEffect effect)
        {
            if(!effect.robot||effect.kind!=4&&effect.kind<11)return false;
            bool winter=combat.MachineDesign==WinterDelivery.Robot;
            int frame=RobotAssembly.Frame(combat.MachineDesign),style=BattleRobotStyle(frame);
            var tint=winter?Ui.Hex("B7F3FF"):style>0?RobotRigView.StyleAccent(style):frame==0?Ui.Hex("FFC478"):frame==1?Ui.Mint:Ui.Blue;
            particles.Burst(effect.position,visualBudget.Compact?5:14,tint,frame==0?190:140,winter?4:5);
            ImpactRing(effect.position,effect.radius*2,tint,.34f,winter?6:0);
            if(!visualBudget.Compact)ImpactRing(effect.position,effect.radius*1.45f,tint,.22f);
            battleRobot?.Recoil(combat.Elapsed);
            return true;
        }
    }
}

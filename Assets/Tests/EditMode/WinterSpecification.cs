using System;
using System.Collections.Generic;
using ScrapGuard.Core;
namespace ScrapGuard.Tests
{
    public static partial class CoreSpecification
    {
        public static void WinterOwnershipAndRecipe()
        {
            var state=GameState.New();var locked=new Combat(state,0,"locked-winter");
            RobotFixtureParts(locked,12);
            Check(!locked.RobotDesignUnlocked(11)&&!locked.PlanRobot(11,true)&&!locked.ActivateMachine(11),"mail ownership required even with enough parts");
            Check(!CommandDispatcher.Apply(new Economy(state,()=>WinterDelivery.Starts),new GameCommand("mail_claim",WinterDelivery.MailId),true).Success,"offline and development commands cannot grant mail");
            bool rejected=false;
            try{ReplayRecorder.Verify(state,0,"forged-winter",17,new List<ReplayStep>{new ReplayStep{robotPlan=11,robotUpgrade=true}},1);}
            catch(ArgumentException){rejected=true;}
            Check(rejected,"forged replay cannot select unowned robot");
            state.ownedCosmetics.Add(WinterDelivery.Blueprint);
            var owned=new Combat(state,0,"owned-winter");
            Check(owned.RobotDesignUnlocked(11)&&!owned.CanPlanRobot(11,true),"permanent blueprint does not grant per-run combat materials");
            RobotFixtureParts(owned,12);var before=owned.RobotParts;
            Check(owned.PlanRobot(11,true)&&owned.RobotParts[2]==before[2]-4&&owned.RobotParts[0]==before[0]&&owned.RobotParts[1]==before[1],"winter recipe costs exactly four armor parts");
            Check(owned.ActivateMachine(11)&&owned.MachineDesign==11&&owned.RobotDamageReduction<=.15f,"winter boards as bounded guardian");
            Check(RobotAssembly.Frame(11)==2&&RobotAssembly.Support(11)==2&&RobotAssembly.Name(11)=="눈꽃 수호기","catalog maps special design without out of bounds frame");
            for(int id=1;id<=RobotAssembly.Count;id++)Check(RobotAssembly.Frame(id)<3&&RobotAssembly.Recipe(id,0).Length==3,"all robot frames and recipes valid");
        }
        public static void WinterCombatAndReplay()
        {
            var state=GameState.New();state.ownedCosmetics.Add(WinterDelivery.Blueprint);
            float winterDamage=0,guardianDamage=0;
            foreach(int id in new[]{11,9})
            {
                var c=new Combat(state,0,"winter-impact",17);RobotFixtureParts(c,12);c.Enemies.Clear();
                var mob=new Enemy{id=9900,hp=100000,maxHp=100000,position=c.Position+new V2(70,0),role=EnemyRole.Pursuer};
                var boss=new Enemy{id=9901,hp=100000,maxHp=100000,position=c.Position+new V2(120,0),role=EnemyRole.Pursuer,finalBoss=true};
                c.Enemies.Add(mob);c.Enemies.Add(boss);
                Check(c.PlanRobot(id,true)&&c.ActivateMachine(id),"winter comparison deploys");c.Tick(ReplayRecorder.Step,new V2());
                if(id==11)
                {
                    winterDamage=c.MachineDamage;
                    Check(mob.slowTime>0&&boss.slowTime==0&&boss.freezeTime==0,"winter slows mobs without freezing boss attacks");
                    Check(c.Effects.Exists(e=>e.kind==12&&e.robot),"winter publishes its own ice impact cue");
                }
                else guardianDamage=c.MachineDamage;
            }
            Check(winterDamage>0&&winterDamage<guardianDamage,"crowd control trades raw damage");
            ReplayRecorder recorder;var live=PlayRobotSeason(state,RobotSeason.Preview,17,11,out recorder);
            Check(live.RobotReport().Exists(r=>r.design==11&&r.builds>0),"winter participates in recorded battle");
            var replay=ReplayRecorder.Verify(state,4,live.RunId,17,recorder.Steps,live.Elapsed+2,RobotSeason.Preview);
            Check(replay.Kills==live.Kills&&Math.Abs(replay.Hp-live.Hp)<.001f&&Math.Abs(replay.MachineDamage-live.MachineDamage)<.01f,"winter replay is deterministic");
        }
    }
}

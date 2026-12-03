using System;
using ScrapGuard.Core;

namespace ScrapGuard.Tests
{
    public static partial class CoreSpecification
    {
        public static void RivetMigrationAndCombat()
        {
            var state=GameState.New();state.heroes.RemoveAt(HeroCatalog.Rivet);state.heroes[1].level=9;
            HeroCatalog.Normalize(state);HeroCatalog.Normalize(state);
            Check(state.heroes.Count==6&&!state.heroes[HeroCatalog.Rivet].unlocked&&state.heroes[1].level==9,"existing five-hero save gains one locked Rivet slot");
            var economy=new Economy(state,()=>Now);
            Check(!economy.SelectHero(HeroCatalog.Rivet).Success&&!economy.RecruitHero(HeroCatalog.Rivet).Success,"coupon character cannot be selected or recruited before server grant");
            state.selectedHero=HeroCatalog.Rivet;state.heroes[HeroCatalog.Rivet].unlocked=true;
            var c=new Combat(state,0,"rivet-mechanics",5);var nearby=new Pickup{id=9000,xp=1,position=c.Position+new V2(110,0)};
            c.Pickups.Add(nearby);c.Tick(.05f,new V2());
            Check(V2.Distance(nearby.position,c.Position)<110,"Rivet passive extends actual pickup attraction radius");
            c.Pickups.Clear();var outer=new Pickup{id=9001,xp=1,position=c.Position+new V2(170,0)};c.Pickups.Add(outer);
            for(int i=0;i<160&&!c.Ended;i++){if(c.Choosing)c.Choose(c.Choices[0]);c.Tick(.05f,new V2());}
            Check(c.IdentityUses==1&&!c.Pickups.Contains(outer),"eight-second pulse collects an existing drop beyond normal attraction range");
            c.Hp=c.MaxHp=100000;
            for(int i=0;i<800&&!c.CanUltimate;i++){if(c.Choosing)c.Choose(c.Choices[0]);c.Tick(.05f,new V2());}
            if(c.Choosing)c.Choose(c.Choices[0]);
            c.Pickups.Clear();c.Enemies.Clear();
            var inside=new Pickup{id=9010,xp=7,part=1,partCount=2,position=c.Position+new V2(340,0)};
            var outside=new Pickup{id=9011,xp=3,position=c.Position+new V2(390,0)};
            c.Pickups.Add(inside);c.Pickups.Add(outside);
            var target=new Enemy{id=9012,hp=100000,maxHp=100000,position=c.Position+new V2(200,0)};c.Enemies.Add(target);
            Check(c.UseUltimate(),"Rivet ultimate can be charged and used");
            Check(inside.position.x==c.Position.x&&outside.position.x==c.Position.x+390&&c.Pickups.Count==2&&inside.xp==7&&inside.partCount==2,"magnetic ultimate moves only in-range existing drops and does not multiply rewards");
            Check(target.hp<100000&&c.UltimateCooldown>0&&!c.UseUltimate(),"magnetic ultimate damages nearby enemies once and respects cooldown");
            var support=new Combat(state,0,"rivet-support",7,false,"",new SupportSnapshot{hero=HeroCatalog.Rivet,power=100});
            support.Elapsed=8;var drop=new Pickup{id=9020,position=support.Position+new V2(220,0),xp=2};support.Pickups.Add(drop);
            Check(support.UseSupport()&&drop.position.x==support.Position.x&&!support.UseSupport(),"Rivet support sweeps existing drops once");
        }
        public static void RivetReplay()
        {
            var state=GameState.New();state.heroes[HeroCatalog.Rivet].unlocked=true;state.selectedHero=HeroCatalog.Rivet;
            var c=new Combat(state,0,"rivet-replay",41);var recorder=new ReplayRecorder();
            for(int i=0;i<1800&&!c.Ended;i++)
            {
                if(c.Choosing){int skill=c.Choices[0];c.Choose(skill);recorder.Choose(skill);}
                if(c.CanUltimate){c.UseUltimate();recorder.Ultimate();}
                c.Tick(ReplayRecorder.Step,recorder.Move(new V2((float)Math.Cos(i*.02),(float)Math.Sin(i*.02))));
            }
            if(!c.Ended)c.Abandon();
            var replay=ReplayRecorder.Verify(state,0,c.RunId,41,recorder.Steps,65);
            Check(replay.Hp==c.Hp&&replay.Kills==c.Kills&&replay.IdentityUses==c.IdentityUses&&replay.UltimateUses==c.UltimateUses,"Rivet passive and ultimate replay deterministically");
            Check(c.IdentityUses>0&&c.UltimateUses>0,"Rivet replay exercises both magnetic abilities");
        }
    }
}

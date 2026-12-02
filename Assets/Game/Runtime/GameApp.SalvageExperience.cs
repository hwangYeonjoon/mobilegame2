using ScrapGuard.Core;
using UnityEngine;
using UnityEngine.UI;
namespace ScrapGuard
{
    public partial class GameApp
    {
        RectTransform salvageHud;Text salvageGoal;Image salvageProgress;
        readonly Text[] salvageCounts=new Text[3];readonly Image[] salvageIcons=new Image[3];
        readonly int[] previousSalvage=new int[3];readonly float[] salvagePulse=new float[3];
        RobotRigView salvagePreview;bool salvageWasReady;float salvageReadyAt=-10;
        void SetupSalvageExperience()
        {
            salvageHud=Ui.Box(screen,24,174,492,72,new Color(.025f,.055f,.08f,.9f),true,"Assembly progress").rectTransform;
            salvagePreview=RobotRigView.Draw(salvageHud,4,3,66,robotTargetDesign,1);
            salvageGoal=Ui.Label(salvageHud,"",80,5,398,23,14,Ui.Ink);
            for(int i=0;i<3;i++)
            {
                salvageIcons[i]=SalvageArt.Draw(salvageHud,i+2,80+i*130,29,30);
                salvageCounts[i]=Ui.Label(salvageHud,"",114+i*130,30,87,28,17,Ui.Ink);
                previousSalvage[i]=0;salvagePulse[i]=-10;
            }
            Ui.Box(salvageHud,80,65,396,3,Ui.Raised,false);
            salvageProgress=Ui.Box(salvageHud,80,65,0,3,Ui.Mint,false);
            salvageWasReady=false;salvageReadyAt=-10;
        }
        void RenderSalvageExperience()
        {
            if(salvageHud==null)return;
            bool visible=combat.RobotEnabled&&combat.MachineTime<=0&&!combat.BossArenaActive;
            salvageHud.gameObject.SetActive(visible);
            int design=robotTargetDesign,rank=combat.RobotRank(design);var stock=combat.RobotParts;var cost=combat.RobotRecipe(design);
            int need=0,have=0;
            for(int i=0;i<3;i++)
            {
                need+=cost[i];have+=Mathf.Min(stock[i],cost[i]);
                if(stock[i]>previousSalvage[i])
                {
                    salvagePulse[i]=combat.Elapsed;
                    if(visible){particles.Burst(combat.Position,4,SalvageArt.Tint(i+2),45,2);FeedbackSound(pickupSound);}
                    Track("salvage","part_collected",i,stock[i]-previousSalvage[i]);
                }
                previousSalvage[i]=stock[i];
                float pulse=Mathf.Clamp01(1-(combat.Elapsed-salvagePulse[i])/.45f);
                salvageIcons[i].rectTransform.localScale=Vector3.one*(1+pulse*.22f);
                salvageIcons[i].color=cost[i]>0?Color.white:new Color(1,1,1,.35f);
                salvageCounts[i].text=stock[i]+" / "+cost[i];
                salvageCounts[i].color=cost[i]>0&&stock[i]>=cost[i]?Ui.Mint:cost[i]>0?Ui.Ink:Ui.Muted;
            }
            bool ready=need>0&&have>=need;
            if(ready&&!salvageWasReady){salvageReadyAt=combat.Elapsed;Track("salvage","target_ready",design,combat.Elapsed);}
            salvageWasReady=ready;
            salvageGoal.text=rank>=2?"완성형 보유 · 고철을 모아 다시 탑승":ready?"부품 완성! 아래 조립 버튼을 누르세요":RobotAssembly.Name(design)+" · 전투 부품 회수";
            salvageGoal.color=ready?Ui.Mint:Ui.Ink;
            salvageProgress.rectTransform.sizeDelta=new Vector2(396*(need==0?1:have/(float)need),3);
            salvagePreview.SetDesign(design,ready?2:1,BattleRobotStyle(RobotAssembly.Frame(design)));
            salvagePreview.Animate(combat.Elapsed,false,ready?combat.Elapsed-salvageReadyAt:-1);
            if(visible&&ready&&!playerInDanger&&machineButton!=null&&combat.MachineTime<=0)
            {machineButton.image.color=Ui.Mint;salvageText.color=Ui.Background;salvageText.text="로봇 조립 준비!";}
        }
        void DrawNextRobotIdea(Transform parent,bool won,int nextStage)
        {
            int goal=RobotAssembly.DefaultDesign;
            foreach(int id in new[]{1,5,9,2,6,7,3,4,8})
                if(!State.robotRecords.Exists(r=>r!=null&&r.design==id&&r.rank>0)){goal=id;break;}
            var row=Ui.Box(parent,24,355,444,91,Ui.Background).transform;
            RobotRigView.Draw(row,4,5,80,goal,1);
            Ui.Label(row,"다음에 만들 로봇",94,5,338,24,14,Ui.Mint);
            Ui.Label(row,RobotAssembly.Name(goal),94,32,338,25,19,Ui.Ink);
            Ui.Button(row,"이 조합을 목표로",230,61,202,26,()=>{combat=null;selectedStage=nextStage;SetRobotGoal(goal);},Ui.Raised,true,14);
        }
        void DrawRecipeCards(Transform parent,int[] cost,int[] stock,float y)
        {
            for(int i=0;i<3;i++)
            {
                float x=24+i*150;var row=Ui.Box(parent,x,y,144,89,Ui.Background).transform;
                SalvageArt.Draw(row,i+2,8,10,42);
                Ui.Label(row,RobotAssembly.Parts[i],54,8,82,26,15,cost[i]>0?Ui.Ink:Ui.Muted);
                Ui.Label(row,stock[i]+" / "+cost[i],54,35,82,27,20,cost[i]>0&&stock[i]>=cost[i]?Ui.Mint:Ui.Ink);
                for(int n=0;n<cost[i];n++)Ui.Box(row,10+n*15,75,11,4,n<stock[i]?SalvageArt.Tint(i+2):Ui.Raised,false);
            }
        }
    }
}

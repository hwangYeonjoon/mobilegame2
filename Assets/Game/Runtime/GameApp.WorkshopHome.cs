using ScrapGuard.Core;
using UnityEngine;
namespace ScrapGuard
{
    public partial class GameApp
    {
        bool FirstAssemblyJourney {get{return State.clearedStages.Count==0&&!State.robotRecords.Exists(r=>r!=null&&r.rank>0);}}
        void Home()
        {
            bool first=FirstAssemblyJourney;
            int goal=SavedRobotGoal==0?RobotAssembly.DefaultDesign:SavedRobotGoal;
            float height=MenuBottom-486;
            var room=Ui.Box(screen,24,174,492,height,Ui.Panel).rectTransform;
            WorkshopStage.Draw(room,0,0,492,height,RobotRigView.Accent(RobotAssembly.Frame(goal)));
            Ui.Label(room,first?"첫 목표 · 내 로봇 조립":"이번 출격에서 만들 로봇",18,12,456,26,17,Ui.Mint,TextAnchor.MiddleCenter);
            float robotSize=Mathf.Min(420,height-84),robotY=38+(height-84-robotSize)/2;
            var robot=RobotRigView.Draw(room,(492-robotSize)/2,robotY,robotSize,goal,1,RobotStyles.Active(State,RobotAssembly.Frame(goal)));
            robot.gameObject.AddComponent<HangarRobotMotion>();
            Ui.Label(room,RobotAssembly.Name(goal),18,height-45,456,30,23,Ui.Ink,TextAnchor.MiddleCenter);
            var journey=Ui.Box(screen,24,MenuBottom-300,492,106,Ui.Panel).transform;
            string[] labels={"적 처치","부품 회수","로봇 조립"};
            for(int i=0;i<3;i++)
            {
                float x=12+i*164;
                if(i==0)SalvageArt.Draw(journey,2,x+48,10,40);
                else if(i==1)SalvageArt.Draw(journey,3,x+48,10,40);
                else RobotRigView.Draw(journey,x+43,4,54,goal,1);
                Ui.Label(journey,labels[i],x,59,140,28,18,Ui.Ink,TextAnchor.MiddleCenter);
                if(i<2)Ui.Label(journey,"›",x+143,21,20,26,24,Ui.Muted,TextAnchor.MiddleCenter);
            }
            if(first)
                Ui.Label(screen,"움직이면 자동 공격 · 떨어진 부품을 모아보세요",24,MenuBottom-181,492,49,18,Ui.Ink,TextAnchor.MiddleCenter);
            else
            {
                Ui.Button(screen,"조립 목표 바꾸기",24,MenuBottom-181,238,48,()=>Show("robots"),Ui.Raised,true,17);
                Ui.Button(screen,"작전 지도 · "+(selectedStage+1).ToString("D2"),278,MenuBottom-181,238,48,()=>CampaignMap(),Ui.Raised,true,17);
            }
            bool finished=State.clearedStages.Count>=Campaign.Count&&selectedStage==Campaign.Count-1;
            Ui.Button(screen,finished?"주간 로봇 도전 →":first?"첫 로봇 만들러 출격 →":"작전 "+(selectedStage+1).ToString("D2")+" 출격 →",24,MenuBottom-118,492,72,()=>{if(finished)Show("weekly");else CampaignLaunch();},Ui.Mint,true,23);
            Ui.Label(screen,first?"회수한 부품으로 전투 중 조립해요":Campaign.Regions[Campaign.Get(selectedStage).Region]+" · "+Campaign.Get(selectedStage).Objective,24,MenuBottom-38,492,29,15,Ui.Muted,TextAnchor.MiddleCenter);
        }
    }
    public sealed class HangarRobotMotion : MonoBehaviour
    {
        RobotRigView robot;
        void Awake(){robot=GetComponent<RobotRigView>();}
        void Update(){if(robot!=null)robot.Animate(Time.unscaledTime,false);}
    }
}

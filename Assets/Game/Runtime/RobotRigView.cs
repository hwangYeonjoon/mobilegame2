using ScrapGuard.Core;
using UnityEngine;
using UnityEngine.UI;
namespace ScrapGuard
{
    // Three complete chassis sprites, shared by battle, workshop and public profile.
    public sealed class RobotRigView : MonoBehaviour
    {
        Image body;readonly Image[] modules=new Image[2];Outline outline;RectTransform socket,rankRing,arrivalRing;int design=-1,rank=-1,style=-1;float size;
        static readonly string[] Art={"RobotFrame-artillery-v1","RobotFrame-walker-v1","RobotFrame-fortress-v1"};
        float firedAt=-10;
        public void Recoil(float time){firedAt=time;}
        public static RobotRigView Draw(Transform parent,float x,float y,float size,int id,int level=1,int appearance=0)
        {
            var root=Ui.Rect(parent,"Assembled robot",x,y,size,size);var view=root.gameObject.AddComponent<RobotRigView>();view.size=size;
            view.rankRing=CombatRing.Create(root,size*.88f,new Color(.4f,1,.8f,.22f),.012f);view.rankRing.anchoredPosition=new Vector2(size*.5f,-size*.52f);
            view.body=Ui.Box(root,0,0,size,size,Color.white,false);view.body.preserveAspect=true;
            view.outline=view.body.gameObject.AddComponent<Outline>();float edge=Mathf.Min(2.5f,size*.007f);view.outline.effectDistance=new Vector2(edge,-edge);
            view.arrivalRing=CombatRing.Create(root,size*.9f,Ui.Blue,.018f);view.arrivalRing.anchoredPosition=new Vector2(size*.5f,-size*.52f);view.arrivalRing.gameObject.SetActive(false);
            view.socket=CombatRing.Create(root,size*.12f,Ui.Blue,.16f);view.socket.anchoredPosition=new Vector2(size*.5f,-size*.52f);
            for(int i=0;i<2;i++)view.modules[i]=SalvageArt.Draw(view.body.transform,2,size*(i==0?.01f:.74f),size*.48f,size*.25f);
            view.SetDesign(id,level,appearance);return view;
        }
        public void SetDesign(int id,int level=1,int appearance=0)
        {
            appearance=Mathf.Clamp(appearance,0,4);if(id==design&&level==rank&&style==appearance)return;design=id;rank=level;style=appearance;
            body.sprite=id==WinterDelivery.Robot?ArenaArt.Cell("RobotSnowflower-v1",1,1,0,0):style>=3?ArenaArt.Cell("RobotRescue-v1",3,2,RobotAssembly.Frame(id),style-3):style==0?ArenaArt.Cell(id==RobotSeason.Seeker?"RobotSeeker-v1":Art[RobotAssembly.Frame(id)],1,1,0,0):ArenaArt.Cell("RobotStyles-v1",3,2,RobotAssembly.Frame(id),style-1);
            if(body.sprite==null)Debug.LogError("Missing 2D robot artwork: "+Art[RobotAssembly.Frame(id)]);
            socket.GetComponent<Graphic>().color=Accent(RobotAssembly.Support(id));socket.gameObject.SetActive(level>0);
            outline.effectColor=id==WinterDelivery.Robot?Ui.Hex("B7F3FF"):style>=3?StyleAccent(style):Accent(RobotAssembly.Frame(id));
            int support=RobotAssembly.Support(id);int kind=support==0||support==3?2:support==1?3:4;
            for(int i=0;i<2;i++)
            {
                modules[i].sprite=SalvageArt.Get(kind);modules[i].gameObject.SetActive(level>0&&id!=WinterDelivery.Robot);
                modules[i].rectTransform.anchoredPosition=new Vector2(size*(i==0?.01f:.74f),-size*(support==1?.64f:.43f));
                modules[i].rectTransform.localEulerAngles=new Vector3(0,0,support==0?(i==0?28:-28):0);
                modules[i].rectTransform.localScale=Vector3.one*(level>=2?1.17f:1);
            }
            rankRing.gameObject.SetActive(level>=2);body.color=level==0?new Color(.84f,.88f,.88f,1):Color.white;
        }
        public void SetBattleClarity(bool nearbyEnemy)
        {var c=body.color;c.a=nearbyEnemy?.58f:1;body.color=c;outline.enabled=!nearbyEnemy;foreach(var module in modules){var tint=module.color;tint.a=c.a;module.color=tint;}}
        public void Animate(float time,bool moving,float arrival=-1)
        {
            int frame=RobotAssembly.Frame(design);float cycle=Mathf.Sin(time*(frame==1?12:7));
            float recoil=Mathf.Clamp01(1-(time-firedAt)/.17f);
            body.rectTransform.localScale=new Vector3(1+recoil*.045f,1-recoil*.045f,1);
            body.rectTransform.localEulerAngles=new Vector3(0,0,moving?cycle*(frame==1?2.5f:1):0);
            body.rectTransform.anchoredPosition=new Vector2(0,moving&&frame==1?Mathf.Abs(cycle)*size*.012f:0);
            socket.localScale=Vector3.one*(1+Mathf.Sin(time*8)*.1f);
            bool entering=arrival>=0&&arrival<.65f;arrivalRing.gameObject.SetActive(entering);
            if(entering){float t=arrival/.65f;arrivalRing.localScale=Vector3.one*(.85f+t*(style==1?.8f:.45f));var color=style>0?StyleAccent(style):Accent(frame);color.a=(1-t)*.8f;arrivalRing.GetComponent<Graphic>().color=color;}
        }
        public static Color StyleAccent(int appearance){return appearance==4?Ui.Hex("65DBFF"):appearance==3?Ui.Hex("FFFAE5"):appearance==1?Ui.Gold:Ui.Mint;}
        public static Color Accent(int part){return part==0?Ui.Blue:part==1?Ui.Mint:Ui.Gold;}
    }
}

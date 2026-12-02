using ScrapGuard.Core;
using UnityEngine;
using UnityEngine.UI;
namespace ScrapGuard
{
    public static class SalvageArt
    {
        static readonly string[] Names={"Pickup-energy-v1","Pickup-repair-v1","Pickup-cannon-v1","Pickup-drive-v1","Pickup-armor-v1"};
        public static Sprite Get(int kind){return ArenaArt.Cell(Names[Mathf.Clamp(kind,0,4)],1,1,0,0);}
        public static int Kind(Pickup p){return p.part>=0?2+p.part:p.heal?1:0;}
        public static Color Tint(int kind){return kind==1?Ui.Red:kind==2?Ui.Blue:kind==4?Ui.Gold:Ui.Mint;}
        public static Image Draw(Transform parent,int kind,float x,float y,float size)
        {return InventoryArt.Draw(parent,Get(kind),x,y,size);}
    }

    // Presentation only: collection positions, timing, rewards and replay rules stay authoritative.
    public sealed class SalvagePickupView : MonoBehaviour
    {
        Image art,shadow,halo;RectTransform root;int id=-1;float born;Vector2 previous;
        public static RectTransform Create(Transform parent)
        {
            var r=Ui.Rect(parent,"Salvage pickup",0,0,32,32);
            var v=r.gameObject.AddComponent<SalvagePickupView>();v.root=r;
            v.shadow=Ui.Disc(r,3,24,26,new Color(0,0,0,.28f));v.shadow.rectTransform.sizeDelta=new Vector2(26,8);
            v.halo=Ui.Disc(r,0,0,32,new Color(.3f,1,.8f,.12f));
            v.art=SalvageArt.Draw(r,0,0,0,32);return r;
        }
        public void Render(Pickup p,float time,bool compact)
        {
            int kind=SalvageArt.Kind(p);var position=new Vector2(p.position.x,-p.position.y);
            bool fresh=id!=p.id;
            if(fresh){id=p.id;born=time;previous=position;art.sprite=SalvageArt.Get(kind);}
            float age=time-born;float size=kind>=2?32:kind==1?23:p.xp>2?19:13;
            float moving=(position-previous).magnitude;previous=position;
            float hop=age<.36f?Mathf.Sin(age/.36f*Mathf.PI)*(kind>=2?11:5):0;
            root.anchoredPosition=position-new Vector2(size*.5f,-size*.5f);
            root.localScale=Vector3.one*(size/32f);
            art.rectTransform.anchoredPosition=new Vector2(0,hop);
            art.rectTransform.localEulerAngles=new Vector3(0,0,age<.36f?Mathf.Sin(age*14)*7:0);
            shadow.gameObject.SetActive(kind>0&&!compact);
            halo.gameObject.SetActive(kind>=2);
            var c=SalvageArt.Tint(kind);c.a=moving>1?.24f:.08f+Mathf.Sin(time*3+p.id)*.025f;halo.color=c;
            art.color=Color.white;
        }
    }
}

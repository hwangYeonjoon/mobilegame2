using UnityEngine;
using UnityEngine.UI;
namespace ScrapGuard
{
    public static class BattleArt
    {
        static Texture2D enemies;
        static readonly Sprite[,] frames = new Sprite[4,4];
        static readonly Sprite[,] roleFrames=new Sprite[6,4],bossFrames=new Sprite[11,4];
        static readonly Sprite[,] regionalFrames=new Sprite[10,6];
        public static Sprite Role(int role,int state,bool boss=false)
        {
            role=Mathf.Clamp(role,0,boss?10:5);state=Mathf.Clamp(state,0,3);
            var cache=boss?bossFrames:roleFrames;
            if(cache[role,state]==null)cache[role,state]=boss?(role>=7&&role<=9?ArenaArt.Cell("ExpansionBosses-v3",4,3,state,role-7):ArenaArt.Cell("RegionBosses-v3",4,8,state,role==10?7:role)):ArenaArt.Cell("EnemyRoles-v4",6,4,role,state);
            return cache[role,state];
        }
        public static Sprite Regional(int region,ScrapGuard.Core.EnemyRole role,int pose=0)
        {
            if(region<0||region>=ScrapGuard.Core.Campaign.Regions.Length)return Role((int)role,pose);
            // Do not construct atlas dictionary keys for every enemy on every frame.
            int index=(int)role;
            if(regionalFrames[region,index]==null)regionalFrames[region,index]=ArenaArt.Cell(region<5?"RegionalEnemies-A-v1":"RegionalEnemies-B-v1",6,5,index,region%5);
            return regionalFrames[region,index];
        }
        public static Sprite Enemy(int kind,int frame)
        {
            if (frames[kind,frame] != null) return frames[kind,frame];
            if (enemies == null) enemies = Resources.Load<Texture2D>("Art/Enemies-v1");
            if (enemies == null) return null;
            float sx = enemies.width/1254f, sy = enemies.height/1254f;
            int[] xs = {0,319,627,943,1254}, ys = {0,300,583,886,1254};
            frames[kind,frame] = Sprite.Create(enemies,new Rect(xs[frame]*sx,enemies.height-ys[kind+1]*sy,(xs[frame+1]-xs[frame])*sx,(ys[kind+1]-ys[kind])*sy),new Vector2(.5f,.5f),100,0,SpriteMeshType.FullRect);
            return frames[kind,frame];
        }
        public static void Floor(Transform parent,int stage,bool challenge=false)
        {
            ArenaScenery.Build(parent,stage,challenge);
        }
        public static Color RoleColor(ScrapGuard.Core.EnemyRole role)
        {
            return new[]{Color.white,Ui.Hex("FFC273"),Ui.Hex("D8B0FF"),Ui.Hex("FF8D7A"),Ui.Hex("89D8ED"),Ui.Hex("FF96B5")}[(int)role];
        }
        public static string RoleMark(ScrapGuard.Core.EnemyRole role)
        {
            return new[]{"","»","⊕","!","◇","+"}[(int)role];
        }
    }

    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class CombatRing : MaskableGraphic
    {
        public float Thickness = .065f;
        public int Spokes;
        protected override void OnPopulateMesh(VertexHelper helper)
        {
            helper.Clear(); var rect = rectTransform.rect; Vector2 center = rect.center;
            float radius = Mathf.Min(rect.width,rect.height)*.5f;
            for (int i=0;i<=64;i++)
            {
                float a = i*Mathf.PI*2/64; Vector2 dir = new Vector2(Mathf.Cos(a),Mathf.Sin(a));
                helper.AddVert(center+dir*radius,color,Vector2.zero);
                helper.AddVert(center+dir*radius*(1-Thickness),color,Vector2.zero);
                if(i==0)continue; int n=i*2; helper.AddTriangle(n-2,n,n-1);helper.AddTriangle(n-1,n,n+1);
            }
            for(int i=0;i<Spokes;i++)
            {
                float a=i*Mathf.PI*2/Spokes;var dir=new Vector2(Mathf.Cos(a),Mathf.Sin(a));var side=new Vector2(-dir.y,dir.x)*1.4f;
                int n=helper.currentVertCount;helper.AddVert(center+dir*radius*.55f-side,color,Vector2.zero);helper.AddVert(center+dir*radius*.55f+side,color,Vector2.zero);
                helper.AddVert(center+dir*radius*.94f+side,color,Vector2.zero);helper.AddVert(center+dir*radius*.94f-side,color,Vector2.zero);
                helper.AddTriangle(n,n+1,n+2);helper.AddTriangle(n,n+2,n+3);
            }
        }
        public static RectTransform Create(Transform parent,float diameter,Color color,float thickness=.065f)
        {
            var rect=Ui.Rect(parent,"CombatRing",0,0,diameter,diameter);rect.pivot=new Vector2(.5f,.5f);
            var ring=rect.gameObject.AddComponent<CombatRing>();ring.color=color;ring.Thickness=thickness;ring.raycastTarget=false;return rect;
        }
    }
}

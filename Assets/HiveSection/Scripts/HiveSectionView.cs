using System;
using System.Collections.Generic;
using UnityEngine;

namespace FlowerKingdom.Hive {
    public sealed class HiveSectionView : MonoBehaviour {
        public GameObject inside, outside, editorPreview;
        public Camera hiveCamera, gardenCamera;
        public GameObject[] geometry, activeRooms, buildingRooms, bees;
        public bool startWithDevelopedHive=true;
        public AudioClip[] cues;
        public AudioSource speaker;
        const string Prefix="FlowerKingdom.HiveSection07.";
        string Key => Prefix+(startWithDevelopedHive?"developed":"founder");
        ColonyInterior state;
        Transform[] slots=new Transform[19];
        GameObject[] roomView=new GameObject[19], broodView=new GameObject[19], tiles=new GameObject[19];
        int[] previousRoom=new int[19],previousStage=new int[19];
        readonly List<Transform> residents=new List<Transform>();
        readonly List<int> roles=new List<int>();
        Transform foragingParty;
        int selected,oldRoster=-1;
        bool garden,zoom;
        Vector2 scroll;
        float saveClock,noticeTime;
        string notice="";
        static readonly string[] StageText={"Trứng","Ấu trùng","Nhộng vít nắp","Ong cắn nắp chui ra"};
        static readonly string[] Short={"＋","Chúa","Sáp","Ấu trùng","Kho","Vũ điệu","Vệ binh","Viện","Chúa non"};
        void Awake(){
            if(editorPreview)editorPreview.SetActive(false);
            state=ColonyInterior.Create(startWithDevelopedHive);
            if(PlayerPrefs.HasKey(Key)){
                try {var loaded=JsonUtility.FromJson<ColonyInterior>(PlayerPrefs.GetString(Key));if(Valid(loaded))state=loaded;}
                catch(ArgumentException){Debug.LogWarning("Hive Section: using initial colony.");}
            }
            for(int i=0;i<19;i++){
                var t=new GameObject("Cell "+i).transform;t.SetParent(inside.transform,false);
                Vector2 p=ColonyInterior.Position(i);t.localPosition=new Vector3(p.x,p.y,0);slots[i]=t;
                tiles[i]=Instantiate(geometry[1],t,false);previousStage[i]=-2;previousRoom[i]=-2;
            }
            Instantiate(geometry[0],inside.transform,false);
            foragingParty=new GameObject("Đội ngoài rừng").transform;foragingParty.SetParent(outside.transform,false);
            SetView(false);Refresh();
        }
        static bool Valid(ColonyInterior s){
            if(s==null||s.level<1||s.level>3||s.cells==null||s.cells.Length!=19||s.cells[0]==null||s.cells[0].room!=Room.Queen)return false;
            foreach(var c in s.cells)if(c==null||c.queue==null||(int)c.room<0||(int)c.room>8)return false;
            return true;
        }
        void Save(){if(state!=null){PlayerPrefs.SetString(Key,JsonUtility.ToJson(state));PlayerPrefs.Save();}}
        void OnApplicationPause(bool p){if(p)Save();}
        void OnDisable(){Save();}
        void SetView(bool exterior){
            garden=exterior;inside.SetActive(!garden);outside.SetActive(garden);zoom=false;scroll=Vector2.zero;
        }
        void Sound(string id){
            if(cues==null||speaker==null)return;
            foreach(var clip in cues)if(clip&&clip.name.StartsWith(id+"_",StringComparison.Ordinal)){speaker.PlayOneShot(clip,.65f);break;}
        }
        void Result(string error,string success,string cue){
            notice=error??success;noticeTime=Time.unscaledTime+3.6f;
            if(error==null){Sound(cue);Refresh();Save();}
        }
        static Transform AddModel(GameObject src,Transform parent,Vector3 pos,float width,Quaternion rotation){
            var holder=new GameObject(src.name).transform;holder.SetParent(parent,false);holder.localPosition=pos;
            var art=Instantiate(src,holder,false);art.transform.localPosition=Vector3.zero;art.transform.localRotation=rotation;
            foreach(var lod in art.GetComponentsInChildren<LODGroup>())lod.ForceLOD(0);
            var renderers=art.GetComponentsInChildren<Renderer>(true);
            if(renderers.Length>0){
                Bounds bounds=new Bounds();bool first=true;
                foreach(var r in renderers){
                    Bounds local=r.localBounds;
                    for(int j=0;j<8;j++){
                        Vector3 sign=new Vector3((j&1)==0?-1:1,(j&2)==0?-1:1,(j&4)==0?-1:1);
                        Vector3 v=holder.InverseTransformPoint(r.transform.TransformPoint(local.center+Vector3.Scale(local.extents,sign)));
                        if(first){bounds=new Bounds(v,Vector3.zero);first=false;}else bounds.Encapsulate(v);
                    }
                }
                float scale=width/Mathf.Max(.001f,Mathf.Max(bounds.size.x,Mathf.Max(bounds.size.y,bounds.size.z)));
                art.transform.localScale*=scale;art.transform.localPosition-=bounds.center*scale;
            }
            foreach(var lod in art.GetComponentsInChildren<LODGroup>())lod.ForceLOD(lod.lodCount>1?1:0);
            return holder;
        }
        void Refresh(){
            for(int i=0;i<19;i++){
                var c=state.cells[i];slots[i].gameObject.SetActive(i<state.Open);
                int stamp=(int)c.room+(c.buildLeft>0?10:0);
                if(previousRoom[i]!=stamp){
                    previousRoom[i]=stamp;if(roomView[i])Destroy(roomView[i]);
                    if(c.room!=Room.Empty){
                        var src=(c.buildLeft>0?buildingRooms:activeRooms)[(int)c.room-1];
                        roomView[i]=AddModel(src,slots[i],new Vector3(0,0,-.22f),1.48f,Quaternion.Euler(-90,0,0)).gameObject;
                    }
                }
                int stage=-1;
                if(c.queue.Count>0&&(c.room==Room.Brood||c.room==Room.Princess)){
                    var b=c.queue[0];stage=Mathf.Min(3,(int)((1-b.left/b.duration)*4));
                }
                if(previousStage[i]!=stage){
                    previousStage[i]=stage;if(broodView[i])Destroy(broodView[i]);
                    if(stage>=0){
                        broodView[i]=new GameObject(StageText[stage]);broodView[i].transform.SetParent(slots[i],false);
                        int qty=c.queue[0].order==Order.Worker||c.queue[0].order==Order.Guard?2:1;
                        for(int k=0;k<qty;k++){
                            var v=Instantiate(geometry[stage+2],broodView[i].transform,false);
                            v.transform.localPosition=new Vector3(qty==1?0:(k==0?-.26f:.26f),-.03f,-.59f);
                            v.transform.localScale=Vector3.one*.72f;
                        }
                    }
                }
            }
            int stampRoster=state.Population*10000+state.workers*100+state.trip*10+state.princesses;
            if(stampRoster!=oldRoster){
                oldRoster=stampRoster;foreach(var t in residents)if(t)Destroy(t.gameObject);residents.Clear();roles.Clear();
                AddResidents(0,1);AddResidents(1,Mathf.Min(6,state.workers-(state.trip==1||state.trip==2?4:0)));
                AddResidents(2,Mathf.Min(2,state.FreeScouts));AddResidents(3,Mathf.Min(3,state.guards));if(state.princesses>0)AddResidents(4,1);
                for(int k=foragingParty.childCount-1;k>=0;k--)Destroy(foragingParty.GetChild(k).gameObject);
                for(int k=0;k<(state.trip==3?1:state.trip==0?0:4);k++)
                    AddModel(bees[state.trip==3?2:1],foragingParty,new Vector3((k%2)*.38f,0,(k/2)*.35f),.43f,Quaternion.identity);
            }
        }
        void Hatch(int cell,Order o){
            int role=o==Order.Guard?3:o==Order.Scout?2:o==Order.Princess?0:1;
            int count=o==Order.Worker||o==Order.Guard?2:1;
            for(int i=0;i<count;i++)StartCoroutine(LeaveCell(cell,role,i));
        }
        System.Collections.IEnumerator LeaveCell(int cell,int role,int index){
            Vector2 p=ColonyInterior.Position(cell);
            Vector2 end=role==3?Anchor(Room.Guard):role==0?Anchor(Room.Princess):ColonyInterior.Position(5);
            var t=AddModel(bees[role],inside.transform,Vector3.zero,.48f,Quaternion.Euler(-90,0,0));
            for(float elapsed=0;elapsed<3.2f;elapsed+=Time.deltaTime){
                float u=Mathf.SmoothStep(0,1,Mathf.Clamp01((elapsed-index*.24f)/2.65f));
                Vector2 q=Vector2.Lerp(p,end,u)+new Vector2((index==0?-.24f:.24f)*Mathf.Sin(u*Mathf.PI),.21f*Mathf.Sin(u*Mathf.PI));
                t.localPosition=new Vector3(q.x,q.y,-.93f);t.localScale=Vector3.one*Mathf.Lerp(.27f,1,Mathf.Min(1,u*3+.08f));
                yield return null;
            }
            Destroy(t.gameObject);
        }
        void AddResidents(int role,int count){
            for(int i=0;i<count;i++){residents.Add(AddModel(bees[role==4?0:role],inside.transform,Vector3.zero,role==0?.85f:role==4?.61f:role==3?.52f:.38f,Quaternion.Euler(-90,0,0)));roles.Add(role);}
        }
        Vector2 Anchor(Room r){for(int i=0;i<state.Open;i++)if(state.cells[i].room==r&&state.cells[i].Ready)return ColonyInterior.Position(i);return Vector2.zero;}
        void AnimateBees(){
            float t=Time.time;
            for(int i=0;i<residents.Count;i++){
                int role=roles[i];float a=t*(role==3?.75f:.43f)+i*2.40f;Vector2 p;
                if(role==0||role==4){p=Anchor(role==4?Room.Princess:Room.Queen)+new Vector2(.045f*Mathf.Sin(a),.08f*Mathf.Cos(a));}
                else if(role==3){p=Anchor(Room.Guard)+new Vector2(.73f*Mathf.Cos(a),.56f*Mathf.Sin(a));}
                else if(role==2){p=ColonyInterior.Position(6)+new Vector2(.48f*Mathf.Cos(a),.27f*Mathf.Sin(a));}
                else{
                    Vector2 end=Anchor(i%2==0?Room.Brood:Room.Wax);
                    if(end==Vector2.zero)end=ColonyInterior.Position(1);
                    p=Vector2.Lerp(ColonyInterior.Position(5),end,.5f+.5f*Mathf.Sin(a))+new Vector2(.23f*Mathf.Sin(i),.14f*Mathf.Cos(a+i));
                }
                residents[i].localPosition=new Vector3(p.x,p.y,-.83f);
                residents[i].localRotation=Quaternion.Euler(0,0,role==0?-36+4*Mathf.Sin(a):role==3?a*Mathf.Rad2Deg+90:20+60*Mathf.Sin(a));
            }
        }
        void Update(){
            if(state.Tick(Time.deltaTime,Sound,Hatch)){Refresh();Save();}else RefreshStages();
            if((saveClock+=Time.unscaledDeltaTime)>8){saveClock=0;Save();}
            if(garden){
                if(state.trip!=0){
                    float dur=state.trip==3?9:state.discovered>=3?14:18;
                    float p=1-state.tripLeft/dur;Vector3 dest=state.trip==1?new Vector3(-2,.92f,-1.6f):state.trip==2?new Vector3(1,1,-3.5f):new Vector3(4,1.1f,2);
                    float f=Mathf.Min(1,Mathf.Min(p,1-p)*3);
                    foragingParty.localPosition=Vector3.Lerp(new Vector3(-4,1,1),dest,f)+Vector3.up*(.25f*Mathf.Sin(f*Mathf.PI));
                }
            }else{
                AnimateBees();Vector2 p=zoom?ColonyInterior.Position(selected):Vector2.zero;
                float width=zoom?2.0f:5.1f,height=zoom?2.1f:5.55f;
                // Keep the comb in the space between the title bar and management panel.
                var safe=Screen.safeArea;
                hiveCamera.rect=new Rect(safe.x/Screen.width,(safe.y+safe.height*.32f)/Screen.height,safe.width/Screen.width,safe.height*.55f/Screen.height);
                hiveCamera.aspect=safe.width/(safe.height*.55f);
                hiveCamera.orthographicSize=Mathf.Max(height,width/hiveCamera.aspect);
                hiveCamera.transform.position=new Vector3(p.x,p.y,-16);
            }
        }
        void RefreshStages(){
            for(int i=0;i<state.Open;i++){var c=state.cells[i];if(c.queue.Count==0||(c.room!=Room.Brood&&c.room!=Room.Princess))continue;
                var b=c.queue[0];if(Mathf.Min(3,(int)((1-b.left/b.duration)*4))!=previousStage[i]){Refresh();break;}
            }
        }
        GUIStyle header,small,button,bg;
        void Styles(){
            if(header!=null)return;
            header=new GUIStyle(GUI.skin.label){fontSize=21,fontStyle=FontStyle.Bold};header.normal.textColor=new Color(1,.84f,.55f);
            small=new GUIStyle(GUI.skin.label){fontSize=15,wordWrap=true};small.normal.textColor=new Color(.96f,.92f,.82f);
            button=new GUIStyle(GUI.skin.button){fontSize=15,wordWrap=true};
            bg=new GUIStyle(GUI.skin.box);bg.normal.background=Texture2D.whiteTexture;
        }
        void Panel(Rect r){Color c=GUI.color;GUI.color=new Color(.105f,.105f,.085f,.98f);GUI.Box(r,GUIContent.none,bg);GUI.color=c;}
        bool Btn(string label){return GUILayout.Button(label,button,GUILayout.MinHeight(40));}
        void SelectCell(int i){selected=i;scroll=Vector2.zero;}
        void OnGUI(){
            if(state==null)return;Styles();Rect safe=Screen.safeArea;
            float scale=Mathf.Clamp(Mathf.Min(safe.width/415f,safe.height/730f),.60f,3.5f);
            var matrix=GUI.matrix;GUI.matrix=Matrix4x4.TRS(new Vector3(safe.x,Screen.height-safe.yMax,0),Quaternion.identity,Vector3.one*scale);
            float w=safe.width/scale,h=safe.height/scale,top=h*.13f,foot=h*.32f;
            Panel(new Rect(0,0,w,top));GUI.Label(new Rect(12,4,w-122,30),garden?"Bìa rừng":"Hốc nhãn · Tổ cấp "+state.level,header);
            if(GUI.Button(new Rect(w-112,6,104,38),garden?"Về tổ":"Ra vườn",button))SetView(!garden);
            GUI.Label(new Rect(12,36,w-24,25),"Mật "+state.nectar+"    Phấn "+state.pollen+"    Sáp "+state.wax+"    Quân số "+state.Population+"/"+state.Cap,small);
            GUI.Label(new Rect(12,60,w-24,29),"Thợ "+state.workers+"   ·   Trinh sát "+state.scouts+"   ·   Vệ binh "+state.guards+(state.princesses>0?"   ·   Chúa non 1":""),small);
            if(!garden){
                for(int i=0;i<state.Open;i++){
                    if(zoom && i!=selected)continue;
                    Vector3 point=hiveCamera.WorldToScreenPoint(slots[i].position+Vector3.down*.57f);
                    float x=(point.x-safe.x)/scale,y=(safe.yMax-point.y)/scale;
                    if(y<top||y>h-foot-9)continue;
                    string name=Short[(int)state.cells[i].room];
                    float wide=name=="＋"?30:Mathf.Min(76,32+name.Length*4);
                    if(state.cells[i].room==Room.Empty&&!state.Adjacent(i))continue;
                    var old=GUI.backgroundColor;GUI.backgroundColor=i==selected?new Color(1,.72f,.25f):Color.white;
                    if(GUI.Button(new Rect(x-wide*.5f,y-13,wide,27),name,button))SelectCell(i);GUI.backgroundColor=old;
                }
            }
            Panel(new Rect(0,h-foot,w,foot));GUILayout.BeginArea(new Rect(12,h-foot+5,w-24,foot-9));
            scroll=GUILayout.BeginScrollView(scroll);
            if(garden)GardenPanel();else InteriorPanel();
            if(Time.unscaledTime<noticeTime)GUILayout.Label(notice,small);
            GUILayout.EndScrollView();GUILayout.EndArea();GUI.matrix=matrix;
        }
        void GardenPanel(){
            GUILayout.Label("Khai thác ngoài tổ   ·   "+state.discovered+"/3 bãi đã dò",header);
            if(state.trip!=0){GUILayout.Label((state.trip==3?"Trinh sát khảo sát":"4 ong thợ đang lấy "+(state.trip==1?"mật":"phấn"))+"  ·  "+Mathf.CeilToInt(state.tripLeft)+" s đến khi về tổ",small);return;}
            if(Btn("Gửi 4 thợ lấy 8 mật"))Result(state.Dispatch(1),"Đội đã rời tổ.","Dispatch");
            if(state.discovered>=2&&Btn("Gửi 4 thợ lấy 8 phấn"))Result(state.Dispatch(2),"Đội đã rời tổ.","Dispatch");
            if(state.discovered<3&&Btn(state.discovered==1?"Dò bãi phấn":"Dò đường tắt"))Result(state.Dispatch(3),"Trinh sát bắt đầu khảo sát.","Dispatch");
        }
        void InteriorPanel(){
            var c=state.cells[selected];GUILayout.BeginHorizontal();
            GUILayout.Label(ColonyInterior.RoomNames[(int)c.room],header);
            if(GUILayout.Button(zoom?"Toàn tổ":"Xem gần",button,GUILayout.Width(96),GUILayout.Height(32)))zoom=!zoom;
            GUILayout.EndHorizontal();
            if(c.buildLeft>0){GUILayout.Label("Thợ đang xây  ·  "+Mathf.CeilToInt(c.buildLeft)+" s",small);return;}
            if(c.room==Room.Empty){
                GUILayout.Label(state.Adjacent(selected)?"Xây phòng trên ô này":"Cần mở rộng từ một phòng liền kề.",small);
                for(int n=3;n<=8;n++){Room r=(Room)n;if(Btn(ColonyInterior.RoomNames[n]+"   ·   "+ColonyInterior.BuildWax[n]+" sáp"+(ColonyInterior.BuildPollen[n]>0?" + "+ColonyInterior.BuildPollen[n]+" phấn":"")+"   ·   "+ColonyInterior.BuildTime[n]+" s"))Result(state.Build(selected,r),"Đã cử thợ xây phòng.","BuildStart");}return;
            }
            if(c.queue.Count>0){
                var b=c.queue[0];string stage=previousStage[selected]>=0?" · "+StageText[previousStage[selected]]:"";
                GUILayout.Label(ColonyInterior.Names[(int)b.order]+stage+" · "+Mathf.CeilToInt(b.left)+" s   |   Đợi "+(c.queue.Count-1),small);
                Rect bar=GUILayoutUtility.GetRect(10,7,GUILayout.ExpandWidth(true));GUI.color=new Color(.31f,.26f,.18f);GUI.DrawTexture(bar,Texture2D.whiteTexture);
                bar.width*=Mathf.Clamp01(1-b.left/b.duration);GUI.color=new Color(.95f,.68f,.25f);GUI.DrawTexture(bar,Texture2D.whiteTexture);GUI.color=Color.white;
            }
            switch(c.room){
            case Room.Queen:
                GUILayout.Label("Thợ rảnh "+state.FreeWorkers+"   ·   Trinh sát ở nhà "+state.FreeScouts+"   ·   Chỗ đã giữ cho lứa mới "+state.Reserved(),small);
                if(state.level<3)OrderButton(Order.Upgrade);break;
            case Room.Wax:OrderButton(Order.Press);break;
            case Room.Brood:OrderButton(Order.Worker);OrderButton(Order.Scout);OrderButton(Order.Guard);break;
            case Room.Guard:
                GUILayout.Label("Vệ binh đi tuần quanh trạm. Mỗi lứa mới gồm 2 vệ binh và dùng một hàng ấp.",small);
                if(Btn("Chọn buồng ấu trùng để huấn luyện")){
                    int at=Array.FindIndex(state.cells,x=>x.Ready&&x.room==Room.Brood);
                    if(at>=0)SelectCell(at);else Result("Cần xây buồng ấu trùng trước.","","");
                }break;
            case Room.Princess:OrderButton(Order.Princess);break;
            case Room.Store:GUILayout.Label("Kho toàn tổ   ·   Mật "+state.nectar+"/"+state.NectarCap+"   ·   Phấn "+state.pollen+"/"+state.PollenCap+"   ·   Sáp "+state.wax+"/"+state.WaxCap,small);break;
            case Room.Dance:GUILayout.Label("Sàn chỉ đường đến bãi hoa. Ra vườn để giao chuyến.",small);if(Btn("Mở bản đồ vườn"))SetView(true);break;
            case Room.Institute:GUILayout.Label("Phòng nghiên cứu của các nhánh kiếm ăn, đường bay và phòng thủ.",small);break;
            }
        }
        void OrderButton(Order o){
            state.Cost(o,out int n,out int p,out int w,out int t);
            string cost=n+" mật"+(p>0?" + "+p+" phấn":"")+(w>0?" + "+w+" sáp":"");
            if(Btn(ColonyInterior.Names[(int)o]+"   ·   "+cost+"   ·   "+t+" s"))Result(state.Enqueue(selected,o),"Đã thêm vào hàng.","QueueAdd");
        }
    }
}

using System;
using System.Collections.Generic;
using UnityEngine;

namespace FlowerKingdom.Hive {
    public enum Room { Empty, Queen, Wax, Brood, Store, Dance, Guard, Institute, Princess }
    public enum Order { Worker, Scout, Guard, Princess, Press, Upgrade }
    [Serializable] public class Batch {
        public Order order;
        public float left, duration;
    }
    [Serializable] public class Cell {
        public Room room;
        public float buildLeft, buildTime;
        public List<Batch> queue = new List<Batch>();
        public bool Ready => room != Room.Empty && buildLeft <= 0;
    }
    [Serializable] public class ColonyInterior {
        public Cell[] cells = new Cell[19];
        public int level=1, nectar=20, pollen=8, wax=6, workers=8, scouts=2, guards=2, princesses;
        public int discovered=1, trip; // 1 nectar, 2 pollen, 3 scouting
        public float tripLeft;
        public static readonly string[] RoomNames={"Ô sáp trống","Buồng chúa","Xưởng sáp","Buồng ấu trùng","Kho mật và phấn","Sàn vũ điệu","Trạm vệ binh","Viện chuyển dạng","Buồng chúa non"};
        public static readonly string[] Names={"2 ong thợ","1 trinh sát","2 vệ binh","1 chúa non","2 sáp","Nâng buồng chúa"};
        public static readonly int[] BuildWax={0,0,0,4,6,4,6,6,8};
        public static readonly int[] BuildPollen={0,0,0,0,0,0,0,6,8};
        public static readonly int[] BuildTime={0,0,0,12,20,15,20,25,30};
        static readonly int[] Limits={0,1,1,3,2,1,1,1,1};
        public int Open => level==1?7:level==2?12:19;
        public int Cap => level==1?18:level==2?30:48;
        public int Population => 1+workers+scouts+guards+princesses;
        public int FreeWorkers => workers-(trip==1||trip==2?4:0)-CountBuilding();
        public int FreeScouts => scouts-(trip==3?1:0);
        public int Stores => Count(Room.Store,true);
        public int NectarCap => 60+40*Stores;
        public int PollenCap => 32+20*Stores;
        public int WaxCap => 24+12*Stores;
        public static readonly Vector2Int[] Axial = MakeGrid();
        static Vector2Int[] MakeGrid() {
            var p=new List<Vector2Int>{Vector2Int.zero};
            var directions=new[]{new Vector2Int(-1,1),new Vector2Int(-1,0),new Vector2Int(0,-1),new Vector2Int(1,-1),new Vector2Int(1,0),new Vector2Int(0,1)};
            for(int radius=1;radius<=2;radius++){
                var a=new Vector2Int(radius,0);
                foreach(var dir in directions) for(int j=0;j<radius;j++){p.Add(a);a+=dir;}
            }
            return p.ToArray();
        }
        public static Vector2 Position(int i) {
            var p=Axial[i];return new Vector2(1.425f*p.x,1.64545f*(p.y+.5f*p.x));
        }
        public static ColonyInterior Create(bool developed) {
            var s=new ColonyInterior();
            for(int i=0;i<19;i++)s.cells[i]=new Cell();
            s.cells[0].room=Room.Queen;s.cells[1].room=Room.Wax;
            if(developed) {
                s.level=2; s.nectar=44;s.pollen=20;s.wax=12;s.discovered=2;
                s.cells[2].room=Room.Brood;s.cells[3].room=Room.Store;s.cells[4].room=Room.Guard;
                s.Enqueue(2,Order.Worker);s.cells[2].queue[0].left=10;
            }
            return s;
        }
        int Count(Room r,bool ready=false){int n=0;foreach(var c in cells)if(c.room==r && (!ready||c.Ready))n++;return n;}
        int CountBuilding(){int n=0;foreach(var c in cells)if(c.buildLeft>0)n++;return n;}
        public bool Adjacent(int i){
            for(int j=0;j<Open;j++)if(cells[j].Ready){
                var d=Axial[i]-Axial[j];if(Mathf.Max(Mathf.Abs(d.x),Mathf.Max(Mathf.Abs(d.y),Mathf.Abs(d.x+d.y)))==1)return true;
            }
            return false;
        }
        public string Build(int i, Room r) {
            if(i<0 || i>=Open || cells[i].room!=Room.Empty || !Adjacent(i))return "Chọn ô trống kề một phòng đã hoạt động.";
            int k=(int)r;if(k<3||k>8)return "Loại phòng không hợp lệ.";
            if(Count(r)>=Limits[k])return "Đã đạt giới hạn phòng loại này.";
            if((r==Room.Princess || r==Room.Institute || r==Room.Guard || r==Room.Dance) && level<2)return "Cần buồng chúa cấp 2.";
            if(CountBuilding()>0||FreeWorkers<1)return "Cần một thợ rảnh và hàng xây trống.";
            if(wax<BuildWax[k]||pollen<BuildPollen[k])return "Chưa đủ sáp hoặc phấn.";
            wax-=BuildWax[k];pollen-=BuildPollen[k];cells[i].room=r;cells[i].buildTime=cells[i].buildLeft=BuildTime[k];return null;
        }
        static int Units(Order o){return o==Order.Worker||o==Order.Guard?2:o==Order.Scout||o==Order.Princess?1:0;}
        public int Reserved(){int n=0;foreach(var c in cells)foreach(var b in c.queue)n+=Units(b.order);return n;}
        int Pending(Order o){int n=0;foreach(var c in cells)foreach(var b in c.queue)if(b.order==o)n++;return n;}
        public void Cost(Order o,out int honey,out int dust,out int comb,out int seconds) {
            honey=0;dust=0;comb=0;seconds=0;
            switch(o){
            case Order.Worker:honey=4;dust=2;seconds=15;break;
            case Order.Scout:honey=3;dust=2;seconds=18;break;
            case Order.Guard:honey=6;dust=4;seconds=25;break;
            case Order.Princess:honey=12;dust=8;seconds=45;break;
            case Order.Press:honey=4;seconds=10;break;
            case Order.Upgrade:honey=level==1?12:20;comb=level==1?6:8;seconds=level==1?30:45;break;
            }
        }
        public string Enqueue(int i,Order o) {
            if(i<0||i>=Open||!cells[i].Ready)return "Phòng chưa hoạt động.";
            var c=cells[i];
            Room expected=o==Order.Press?Room.Wax:o==Order.Upgrade?Room.Queen:o==Order.Princess?Room.Princess:Room.Brood;
            if(c.room!=expected)return "Chọn đúng phòng để giao việc.";
            if(o==Order.Guard && Count(Room.Guard,true)==0)return "Dựng trạm vệ binh trước khi huấn luyện.";
            if(o==Order.Princess && (princesses+Pending(o)>0))return "Tổ chỉ nuôi một chúa non.";
            if(o==Order.Upgrade && (level>=3||c.queue.Count!=0))return "Buồng chúa đã đạt cấp tối đa hoặc đang nâng.";
            if(c.queue.Count>=3)return "Hàng đợi đã đầy.";
            if(Population+Reserved()+Units(o)>Cap)return "Đã hết chỗ trong tổ. Hãy nâng buồng chúa.";
            if(o==Order.Press && wax+2*(1+Pending(o))>WaxCap)return "Kho sáp không đủ chỗ.";
            Cost(o,out int h,out int p,out int w,out int t);
            if(nectar<h||pollen<p||wax<w)return "Chưa đủ mật, phấn hoặc sáp.";
            nectar-=h;pollen-=p;wax-=w;c.queue.Add(new Batch{order=o,left=t,duration=t});return null;
        }
        public string Dispatch(int mode){
            if(trip!=0)return "Đang có đội làm nhiệm vụ ngoài rừng.";
            if(mode==3 && (FreeScouts<1||discovered>=3))return "Đã dò hết bãi hoặc thiếu trinh sát.";
            if(mode==2&&discovered<2)return "Cần dò bãi phấn trước.";
            if((mode==1||mode==2)&&FreeWorkers<4)return "Cần bốn ong thợ rảnh.";
            if(mode<1||mode>3)return "Lệnh không hợp lệ.";
            if((mode==1&&nectar+8>NectarCap)||(mode==2&&pollen+8>PollenCap))return "Kho cần ít nhất 8 chỗ trống.";
            trip=mode;tripLeft=mode==3?9:discovered>=3?14:18;return null;
        }
        public bool Tick(float dt,Action<string> notify,Action<int,Order> onHatch) {
            bool changed=false;
            foreach(var c in cells){
                if(c.buildLeft>0){
                    c.buildLeft=Mathf.Max(0,c.buildLeft-dt);
                    if(c.buildLeft==0){changed=true;notify("BuildDone");}
                    continue;
                }
                float step=dt;
                while(c.queue.Count>0 && step>0){
                    var b=c.queue[0];if(b.left>step){b.left-=step;break;}step-=b.left;
                    switch(b.order){
                    case Order.Worker:workers+=2;break;case Order.Scout:scouts++;break;case Order.Guard:guards+=2;break;
                    case Order.Princess:princesses++;break;case Order.Press:wax+=2;break;case Order.Upgrade:level++;break;
                    }
                    if(Units(b.order)>0)onHatch(Array.IndexOf(cells,c),b.order);
                    notify(b.order==Order.Press?"WaxDeposit":b.order==Order.Upgrade?"QueenUpgrade":b.order==Order.Guard?"TrainGuard":b.order==Order.Princess?"QueenHatch":"Hatch");
                    c.queue.RemoveAt(0);changed=true;
                }
            }
            if(trip!=0 && (tripLeft=Mathf.Max(0,tripLeft-dt))==0){
                if(trip==1)nectar+=8;else if(trip==2)pollen+=8;else discovered++;
                notify(trip==1?"NectarDeposit":trip==2?"PollenDeposit":"ScoutReveal");trip=0;changed=true;
            }
            return changed;
        }
    }
}

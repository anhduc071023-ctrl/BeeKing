using UnityEngine;
namespace FlowerKingdom {
 public class InsectMotion : MonoBehaviour {
  public enum Mode { Idle, Walk, Fly, Attack, Hit }
  public Mode mode=Mode.Idle;
  public bool flying, demoCycle;
  public float walkHz=3.2f, wingHz=13f;
  public Transform visual;
  public Transform[] joints;
  Quaternion[] rest; Vector3 basePosition; float elapsed, phase;
  void Awake(){ rest=new Quaternion[joints.Length];for(int i=0;i<joints.Length;i++)rest[i]=joints[i].localRotation; if(visual)basePosition=visual.localPosition;phase=(Mathf.Abs(transform.position.x)*.41f+Mathf.Abs(transform.position.z)*.27f)*6.28f; }
  public void SetMode(Mode next){mode=next;elapsed=0;demoCycle=false;}
  public void Attack(){SetMode(Mode.Attack);}
  public void Hit(){SetMode(Mode.Hit);}
  void Update(){if(rest==null)return;elapsed+=Time.deltaTime;float t=Time.time+phase;Mode active=mode;
   if(demoCycle){float c=(t%8);active=c<1.2f?Mode.Idle:c<5.5f?(flying?Mode.Fly:Mode.Walk):c<6.3f?Mode.Attack:c<6.7f?Mode.Hit:Mode.Idle;}
   else if((mode==Mode.Attack&&elapsed>.8f)||(mode==Mode.Hit&&elapsed>.4f)){mode=Mode.Idle;active=mode;}
   bool airborne=active==Mode.Fly;bool moving=active==Mode.Walk;float strike=active==Mode.Attack?Mathf.Sin(Mathf.PI*Mathf.Clamp01(demoCycle?((t%8)-5.5f)/.8f:elapsed/.8f)):0;
   for(int i=0;i<joints.Length;i++){var j=joints[i];string n=j.name;float s=n.EndsWith("_L")||n.Contains("_L_")?-1:1;Vector3 e=Vector3.zero;
    if(n.StartsWith("Wing")){float f=airborne?Mathf.Sin(t*wingHz*2*Mathf.PI+(n.Contains("Rear")?.7f:0))*38:Mathf.Sin(t*2)*3;e.z=s*f;e.y=s*(airborne?8:23);}
    else if(n.StartsWith("Leg")){int k=n[n.Length-1]-'0';float w=Mathf.Sin(t*walkHz*2*Mathf.PI+k*Mathf.PI+s*Mathf.PI*.5f);e.y=moving?w*18:0;e.z=airborne?s*24:moving?s*Mathf.Max(0,w)*14:0;e.x=strike*8;}
    else if(n.StartsWith("Antenna")){e.y=s*(Mathf.Sin(t*3)*8+strike*12);e.x=Mathf.Sin(t*2.1f)*5;}
    else if(n.StartsWith("Jaw")){e.y=s*(strike*28+Mathf.Sin(t*2)*2);}
    j.localRotation=rest[i]*Quaternion.Euler(e);
   }
   if(visual){visual.localPosition=basePosition+Vector3.up*(airborne?.10f*Mathf.Sin(t*3):moving?.035f*Mathf.Abs(Mathf.Sin(t*walkHz*6.28f)):0)+Vector3.forward*strike*.13f;visual.localRotation=Quaternion.Euler(-strike*12,0,active==Mode.Hit?Mathf.Sin(t*38)*8:airborne?Mathf.Sin(t*2)*4:0);}
  }
 }
}

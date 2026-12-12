using System;
using System.Linq;
using FlowerKingdom.Hive;
using UnityEditor;
using UnityEngine;

public static class HiveSectionChecks {
    static void Require(bool value,string message){if(!value)throw new InvalidOperationException(message);}
    [MenuItem("Flower Kingdom/7 - Verify Hive Growth Rules")]
    public static void Run(){
        Require(ColonyInterior.Axial.Distinct().Count()==19,"Duplicate axial positions");
        var s=ColonyInterior.Create(false);
        Require(s.Open==7 && s.Population==13 && s.FreeWorkers==8,"Founding roster");
        Require(s.Build(2,Room.Brood)==null && s.wax==2 && s.FreeWorkers==7,"Construction payment");
        s.Tick(12,x=>{},(i,o)=>{});
        Require(s.cells[2].Ready && s.FreeWorkers==8,"Builder must return");
        Require(s.Enqueue(2,Order.Worker)==null && s.Reserved()==2 && s.Population==13,"Reserve population once");
        int hatchCount=0;
        s.Tick(14,x=>{},(i,o)=>hatchCount++);
        Require(s.workers==8 && hatchCount==0,"Premature hatch");
        s=JsonUtility.FromJson<ColonyInterior>(JsonUtility.ToJson(s));
        s.Tick(1,x=>{},(i,o)=>hatchCount++);
        s.Tick(1,x=>{},(i,o)=>hatchCount++);
        Require(s.workers==10 && s.Reserved()==0 && hatchCount==1,"Hatch after restore exactly once");
        Require(s.Enqueue(2,Order.Guard)!=null,"Guard station requirement");
        Require(s.Dispatch(1)==null,"Expedition dispatch");int stored=s.nectar;
        s.Tick(5,x=>{},(i,o)=>{});
        Require(s.FreeWorkers==6&&s.nectar==stored,"No deposit before return");
        s.Tick(13,x=>{},(i,o)=>{});s.Tick(10,x=>{},(i,o)=>{});
        Require(s.FreeWorkers==10 && s.nectar==stored+8,"Deposit once, return four workers");
        var d=ColonyInterior.Create(true);
        Require(d.Open==12 && d.Enqueue(2,Order.Guard)==null,"Developed guard batch");
        d.Tick(35,x=>{},(i,o)=>{});
        Require(d.workers==10&&d.guards==4&&d.Reserved()==0,"Two sequential batches");
        Require(d.Enqueue(0,Order.Upgrade)==null,"Tier three costs");
        d.Tick(45,x=>{},(i,o)=>{});
        Require(d.Open==19&&d.Cap==48,"Third expansion ring");
        Debug.Log("Hive Section: all growth rule checks passed.");
    }
}

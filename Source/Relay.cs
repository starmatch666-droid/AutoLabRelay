using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using BackgroundResourceProcessing;
using UnityEngine;
using CommNet;
[assembly: KSPAssembly("AutoLabRelay",1,1)]
[assembly: KSPAssemblyDependency("BackgroundResourceProcessing",0,3)]
[assembly: System.Reflection.AssemblyVersion("1.1.0.0")]
namespace AutoLabRelay {
[KSPAddon(KSPAddon.Startup.AllGameScenes,false)]
public sealed partial class Relay:MonoBehaviour {
    const string Lab="ModuleScienceLab", EC="ElectricCharge";
    static readonly CultureInfo Inv=CultureInfo.InvariantCulture;
    readonly List<string> rows=new List<string>();

    readonly HashSet<Guid> errors=new HashSet<Guid>();
    static string last="";
    bool run=true,background=true;
    int threshold=50;
    float next;
    static bool Scene(){return HighLogic.LoadedSceneIsFlight||HighLogic.LoadedScene==GameScenes.SPACECENTER||HighLogic.LoadedScene==GameScenes.TRACKSTATION;}
    void Update(){
        if(Scene() && ResearchAndDevelopment.Instance!=null)Toolbar();
        if(!Scene()||HighLogic.CurrentGame==null||HighLogic.CurrentGame.Mode==Game.Modes.SANDBOX||ResearchAndDevelopment.Instance==null||(HighLogic.LoadedSceneIsFlight&&!FlightGlobals.ready)||FlightGlobals.fetch==null||Time.timeScale==0)return;
        if(Time.realtimeSinceStartup<next)return;
        next=Time.realtimeSinceStartup+5;
        Discover();
        rows.Clear();
        foreach(var v in FlightGlobals.Vessels.ToArray()){
            if(!v||v.state==Vessel.State.DEAD||v.vesselType==VesselType.Debris||v.vesselType==VesselType.EVA)continue;
            try{Check(v);}catch(Exception e){
                if(errors.Add(v.id))Debug.LogError("[AutoLabRelay] "+v.vesselName+" "+e);
                rows.Add(v.vesselName+" · 检查失败，见 KSP.log");
            }
        }
    }
    // Discover subclasses from actual loaded prefabs, never from part titles.
    readonly HashSet<string> labTypes=new HashSet<string>{Lab};
    readonly HashSet<string> converterTypes=new HashSet<string>{"ModuleScienceConverter"};
    readonly List<string> catalog=new List<string>();
    void Discover(){
        if(catalog.Count!=0||PartLoader.LoadedPartsList==null)return;
        foreach(var item in PartLoader.LoadedPartsList){
            if(item==null||!item.partPrefab)continue;
            var labs=item.partPrefab.FindModulesImplementing<ModuleScienceLab>();
            if(labs.Count==0)continue;
            var converters=item.partPrefab.FindModulesImplementing<ModuleScienceConverter>();
            if(converters.Count==0)continue;
            foreach(var l in labs)labTypes.Add(l.GetType().Name);
            foreach(var c in converters)converterTypes.Add(c.GetType().Name);
            catalog.Add(item.title+"  ·  "+converters[0].scienceCap);
        }
        catalog.Sort(StringComparer.Ordinal);
        Debug.Log("[AutoLabRelay] compatible lab prefabs: "+catalog.Count);
    }
    static string Label(AvailablePart part,double stored,double cap,bool active){
        return (part==null?"实验室":part.title)+"   "+stored.ToString("0.0")+"/"+cap.ToString("0")+(active?"  ":" · 停研  ");
    }
    void Check(Vessel v){
        if(v.loaded){
            if(v.parts==null||v.parts.Count==0)return;
            var labs=v.FindPartModulesImplementing<ModuleScienceLab>();
            if(labs.Count==0)return;
            foreach(var lab in labs){
                if(!lab.isEnabled||!lab.Converter)continue;
                string prefix=v.vesselName+" · 前台\n"+Label(lab.part.partInfo,lab.storedScience,lab.Converter.scienceCap,lab.Converter.IsActivated);
                string why=Blocked(v,lab.storedScience,lab.Converter.scienceCap);
                if(why!=null){rows.Add(prefix+why);continue;}
                var ev=lab.Events["TransmitScience"];
                var txs=v.FindPartModulesImplementing<ModuleDataTransmitter>();
                if(ev==null||!ev.active||txs.Any(t=>t.IsBusy())){rows.Add(prefix+"手动传输中");continue;}
                var tx=Best(txs.Where(t=>t.isEnabled&&t.CanComm()&&t.CanTransmit()));
                if(!tx){rows.Add(prefix+"等待可用天线");continue;}
                double charge,capacity,bill;
                lab.part.GetConnectedResourceTotals(PartResourceLibrary.Instance.GetDefinition(EC).id,out charge,out capacity,true);
                int n=Budget.Batch(lab.storedScience,lab.Converter.scienceCap,threshold,charge,capacity,tx.packetSize,tx.packetResourceCost,out bill);
                if(n==0){rows.Add(prefix+"等待电量");continue;}
                double paid=lab.part.RequestResource(EC,bill);
                if(paid+1e-7<bill){if(paid>0)lab.part.RequestResource(EC,-paid);rows.Add(prefix+"供电受限");continue;}
                lab.storedScience-=n;
                Credit(v,n,paid);
                rows.Add(prefix+"已回传 "+n);
            }
            return;
        }
        var pv=v.protoVessel;
        if(pv==null||!pv.protoPartSnapshots.Any(p=>p.modules.Any(m=>labTypes.Contains(m.moduleName))))return;
        string title=v.vesselName+" · 后台 ";
        if(!background||!run){rows.Add(title+"暂停");return;}
        var brp=v.FindVesselModuleImplementing<BackgroundResourceProcessor>();
        if(!brp||!brp.isActiveAndEnabled){rows.Add(title+"等待 BRP");return;}
        // Let BRP process overdue production/consumption boundaries first.
        if(brp.NextChangepoint<Planetarium.GetUniversalTime()){rows.Add(title+"等待后台结算");return;}
        brp.UpdateBackgroundState();
        bool found=false;
        foreach(var stock in brp.Inventories){
            if(stock.ResourceName!="BRPScience")continue;
            found=true;
            var part=pv.protoPartSnapshots.FirstOrDefault(p=>p.flightID==stock.FlightId);
            bool active=part!=null && part.modules.Any(m=>converterTypes.Contains(m.moduleName)&&m.moduleValues.GetValue("IsActivated")=="True");
            string prefix=title+"\n"+Label(part==null?null:part.partInfo,stock.Amount,stock.MaxAmount,active);
            string why=Blocked(v,stock.Amount,stock.MaxAmount);
            if(why!=null){rows.Add(prefix+why);continue;}
            if(part==null||!stock.ModuleId.HasValue){rows.Add(prefix+"实验室未匹配");continue;}
            var module=part.modules.FirstOrDefault(m=>labTypes.Contains(m.moduleName)&&m.moduleValues.GetValue("persistentId")==stock.ModuleId.Value.ToString(Inv));
            double old;
            if(module==null||module.moduleValues.GetValue("isEnabled")=="False"||!double.TryParse(module.moduleValues.GetValue("storedScience"),NumberStyles.Float,Inv,out old)||
              !Budget.Consistent(stock.Amount,stock.OriginalAmount,old)){rows.Add(prefix+"等待实验室同步");continue;}
            var tx=RemoteAntenna(pv);
            if(!tx){rows.Add(prefix+"等待可用天线");continue;}
            double charge=0,capacity=0,bill;
            foreach(var e in brp.Inventories){
                if(e.ResourceName!=EC||e.ModuleId.HasValue)continue;
                if(e.Snapshot==null||!e.Snapshot.flowState)continue;
                if(!Budget.Consistent(e.Amount,e.OriginalAmount,e.Snapshot.amount)){charge=0;break;}
                charge+=e.Amount;capacity+=e.MaxAmount;
            }
            int n=Budget.Batch(stock.Amount,stock.MaxAmount,threshold,charge,capacity,tx.packetSize,tx.packetResourceCost,out bill);
            if(n==0){rows.Add(prefix+"等待电量");continue;}
            if(v.loaded||v.protoVessel!=pv)continue;
            // Commit BRP inventory, persisted baseline and lab snapshot together.
            // BRP restores Amount + (stock field - OriginalAmount) on load.
            double left=bill;
            foreach(var e in brp.Inventories){
                if(e.ResourceName!=EC||e.ModuleId.HasValue||e.Snapshot==null||!e.Snapshot.flowState||!(e.Amount>0))continue;
                double use=Math.Min(left,e.Amount);
                e.Amount-=use;left-=use;
                e.OriginalAmount=e.Snapshot.amount=e.Amount;
                e.Snapshot.UpdateConfigNodeAmounts();
                if(left<=0)break;
            }
            brp.MarkDirty();
            if(left>1e-6){rows.Add(prefix+"供电受限");continue;}
            double remaining=stock.Amount-n;
            module.moduleValues.SetValue("storedScience",remaining.ToString("R",Inv),true);
            stock.OriginalAmount=stock.Amount=remaining;
            Credit(v,n,bill);
            rows.Add(prefix+"已回传 "+n);
        }
        if(!found)rows.Add(title+"等待 BRP 实验室记录");
    }
    string Blocked(Vessel v,double science,double cap){
        if(!run)return "暂停";
        if(science<Math.Min(threshold,cap))return "积累中";
        if(HighLogic.CurrentGame.Parameters.Difficulty.EnableCommNet&&(v.Connection==null||!v.Connection.IsConnectedHome))return "等待地球链路";
        return null;
    }
    static ModuleDataTransmitter Best(IEnumerable<ModuleDataTransmitter> list){
        return list.Where(t=>t.antennaType!=AntennaType.INTERNAL&&Budget.Valid(t.packetSize)&&Budget.Valid(t.packetResourceCost))
          .OrderBy(t=>t.packetResourceCost/t.packetSize).FirstOrDefault();
    }
    static ModuleDataTransmitter RemoteAntenna(ProtoVessel pv){
        var list=new List<ModuleDataTransmitter>();
        foreach(var p in pv.protoPartSnapshots){
            int i=0;
            foreach(var m in p.modules){
                if(m.moduleName!="ModuleDataTransmitter")continue;
                int index=i++;
                if(m.moduleValues.HasNode("CommsData"))return null;
                if(p.partInfo==null||!p.partInfo.partPrefab||m.moduleValues.GetValue("isEnabled")=="False"||
                  !string.Equals(m.moduleValues.GetValue("canComm"),"True",StringComparison.OrdinalIgnoreCase))continue;
                var tx=p.partInfo.partPrefab.FindModulesImplementing<ModuleDataTransmitter>().ElementAtOrDefault(index);
                if(tx)list.Add(tx);
            }
        }
        return Best(list);
    }
    static void Credit(Vessel v,int n,double bill){
        ResearchAndDevelopment.Instance.AddScience(n,TransactionReasons.ScienceTransmission);
        last=v.vesselName+"  +"+n+" 科研点   −"+bill.ToString("0.##")+" EC";
        Debug.Log("[AutoLabRelay] "+last);
        ScreenMessages.PostScreenMessage(last,4,ScreenMessageStyle.UPPER_CENTER);
    }
}
}


// Minimal doubles for running the production polling and transfer code outside Unity.
using System;
using System.Linq;
using System.Collections.Generic;
using AutoLabRelay;
using BackgroundResourceProcessing;
namespace UnityEngine {
 public class MonoBehaviour {public static implicit operator bool(MonoBehaviour x){return x!=null;}}
 static class Time{public static float realtimeSinceStartup=20,timeScale=1;}
 static class Debug{public static void Log(string x){} public static void LogError(string x){throw new Exception(x);}}
}
class KSPAssembly:Attribute{public KSPAssembly(string n,int a,int b){}}
class KSPAssemblyDependency:KSPAssembly{public KSPAssemblyDependency(string n,int a,int b):base(n,a,b){}}
class KSPAddon:Attribute{public enum Startup{AllGameScenes} public KSPAddon(Startup s,bool b){}}
enum GameScenes{SPACECENTER,TRACKSTATION}
class Game{public enum Modes{Career,SANDBOX} public Modes Mode=Modes.Career; public Game Parameters{get{return this;}} public Game Difficulty{get{return this;}} public bool EnableCommNet=true;}
class HighLogic{public static Game CurrentGame=new Game();public static bool LoadedSceneIsFlight=true;public static GameScenes LoadedScene=GameScenes.SPACECENTER;}
class FlightGlobals{public static List<Vessel> Vessels=new List<Vessel>();public static bool ready=true;public static object fetch=new object();}
class Planetarium{public static double GetUniversalTime(){return 20;}}
enum VesselType{Base,Debris,EVA}
enum TransactionReasons{ScienceTransmission}
enum ScreenMessageStyle{UPPER_CENTER}
class ScreenMessages{public static void PostScreenMessage(string x,int y,ScreenMessageStyle z){}}
class ResearchAndDevelopment{public static ResearchAndDevelopment Instance=new ResearchAndDevelopment(); public int points;public void AddScience(int n,TransactionReasons t){points+=n;}}
class PartResourceLibrary{public static PartResourceLibrary Instance=new PartResourceLibrary();public int id=1;public PartResourceLibrary GetDefinition(string s){return this;}}
class ProtoVessel{public List<Part> protoPartSnapshots=new List<Part>();}
class Vessel:UnityEngine.MonoBehaviour{
 public enum State{ALIVE,DEAD}
 public State state=State.ALIVE;public Guid id=Guid.NewGuid();public VesselType vesselType=VesselType.Base;
 public string vesselName="Test"; public bool loaded=false, IsConnectedHome=true;
 public Vessel Connection{get{return this;}}
 public ProtoVessel protoVessel=new ProtoVessel();
 public List<Part> parts{get{return protoVessel.protoPartSnapshots;}}
 public List<T> FindPartModulesImplementing<T>(){return parts.SelectMany(p=>p.FindModulesImplementing<T>()).ToList();}
 public BackgroundResourceProcessor brp=new BackgroundResourceProcessor();
 public T FindVesselModuleImplementing<T>() where T:class{return brp as T;}
}
class PartLoader{public static List<AvailablePart> LoadedPartsList=new List<AvailablePart>();}
class AvailablePart:UnityEngine.MonoBehaviour{public string title="Lab";public Part partPrefab{get{return (Part)this;}}}
class ModuleScienceConverter:Mod{public int scienceCap=300;}
class CustomLab:ModuleScienceLab{}
class Part:AvailablePart{
 public AvailablePart partInfo{get{return this;}}
 public uint flightID=15;public List<Mod> modules=new List<Mod>();
 public List<T> FindModulesImplementing<T>(){return modules.OfType<T>().ToList();}
 public double ec=900;
 public void GetConnectedResourceTotals(int id,out double a,out double c,bool flow){a=ec;c=1000;}
 public double RequestResource(string s,double x){ec-=x;return x;}
}
class Mod:UnityEngine.MonoBehaviour{
 public bool isEnabled=true;public string moduleName="";public Mod moduleValues{get{return this;}}
 public Dictionary<string,string> fields=new Dictionary<string,string>();
 public string GetValue(string k){return fields.ContainsKey(k)?fields[k]:null;}
 public bool HasNode(string k){return fields.ContainsKey(k);}
 public void SetValue(string k,string v,bool add){fields[k]=v;}
}
class ModuleScienceLab:Mod{
 public ModuleScienceLab Converter{get{return this;}}public int scienceCap=500;
 public bool IsActivated=true,active=true;public float storedScience=0;public Part part=new Part();
 public Dictionary<string,ModuleScienceLab> Events{get{return new Dictionary<string,ModuleScienceLab>{{"TransmitScience",this}};}}
}
namespace CommNet{public enum AntennaType{INTERNAL,DIRECT}}
class ModuleDataTransmitter:Mod{
 public bool busy=false;public bool CanComm(){return true;}public bool CanTransmit(){return true;}public bool IsBusy(){return busy;}
 public CommNet.AntennaType antennaType=CommNet.AntennaType.DIRECT;public double packetSize=2,packetResourceCost=12;
}
namespace BackgroundResourceProcessing{
 class Stock{
 public string ResourceName;public uint? ModuleId=null;public uint FlightId=15;public double Amount,OriginalAmount,MaxAmount,amount=0;
 public Stock Snapshot{get{return this;}}public bool flowState=true;public void UpdateConfigNodeAmounts(){}
 }
 class BackgroundResourceProcessor:UnityEngine.MonoBehaviour{
 public bool isActiveAndEnabled=true; public double NextChangepoint=100;
 public List<Stock> Inventories=new List<Stock>();public void UpdateBackgroundState(){}public void MarkDirty(){}
 }
}
namespace AutoLabRelay{
public sealed partial class Relay{
 void Toolbar(){}
 static void Assert(bool b,string msg){if(!b)throw new Exception(msg);}
 public static void Main(){
 var r=new Relay();var v=new Vessel();var p=new Part();v.parts.Add(p);
 var l=new ModuleScienceLab{moduleName="ModuleScienceLab"};p.modules.Add(l);
 var tx=new ModuleDataTransmitter{moduleName="ModuleDataTransmitter"};p.modules.Add(tx);
 tx.fields["canComm"]="True";l.fields["storedScience"]="3.25";l.fields["persistentId"]="77";
 var s=new Stock{ResourceName="BRPScience",ModuleId=77,Amount=52.25,OriginalAmount=3.25,MaxAmount=500};
 var e=new Stock{ResourceName="ElectricCharge",Amount=900,OriginalAmount=900,amount=900,MaxAmount=1000};
 v.brp.Inventories.Add(s);v.brp.Inventories.Add(e);
 var rd=ResearchAndDevelopment.Instance;
 foreach(var gate in new[]{"signal","off","paused","locked","manual","internal","mismatch","overdue","low","offline"}){
 v.IsConnectedHome=gate!="signal";r.run=gate!="off";r.background=gate!="paused";e.flowState=gate!="locked";
 if(gate=="manual")tx.fields["CommsData"]="yes";
 tx.antennaType=gate=="internal"?CommNet.AntennaType.INTERNAL:CommNet.AntennaType.DIRECT;
 s.OriginalAmount=gate=="mismatch"?5:3.25;v.brp.NextChangepoint=gate=="overdue"?10:100;
 e.Amount=gate=="low"?101:900;tx.fields["canComm"]=gate=="offline"?"False":"True";
 r.Check(v);Assert(rd.points==0&&s.Amount==52.25&&e.Amount==(gate=="low"?101:900),gate);tx.fields.Remove("CommsData");
 }
 tx.fields["canComm"]="True";r.Check(v);r.Check(v);
 Assert(rd.points==52&&s.Amount==0.25&&s.OriginalAmount==0.25&&e.amount==588&&e.OriginalAmount==588,"background");
 v.loaded=true;l.storedScience=(float)(s.Amount+double.Parse(l.fields["storedScience"],Inv)-s.OriginalAmount);
 r.Check(v);Assert(rd.points==52&&l.storedScience==0.25,"restore");
 l.storedScience=120.5f;tx.busy=true;r.Check(v);Assert(rd.points==52,"manual");
 tx.busy=false;r.Check(v);r.Check(v);Assert(rd.points==152&&l.storedScience==20.5f&&l.part.ec==300,"loaded");
 r.threshold=1;r.Check(v);Assert(rd.points==172&&l.storedScience==0.5f&&l.part.ec==180,"threshold");
 double bill;Assert(Budget.Batch(51,500,50,112,1000,2,12,out bill)==2&&bill==12,"reserve");
 Assert(Budget.Batch(49.999,500,50,1000,1000,2,12,out bill)==0,"below");
 Assert(Budget.Batch(50,50,500,1000,1000,2,12,out bill)==50,"cap");
 Assert(Budget.Batch(double.NaN,500,50,1000,1000,2,12,out bill)==0,"nan");
 var remote=new CustomLab{moduleName="CustomLab"};remote.fields["persistentId"]="77";remote.fields["storedScience"]="0.25";
 p.modules.Remove(l);p.modules.Add(remote);p.modules.Add(new ModuleScienceConverter());
 PartLoader.LoadedPartsList.Add(p);r.Discover();r.Discover();
 Assert(r.catalog.Count==1&&r.labTypes.Contains("CustomLab"),"discovery");
 v.loaded=false;s.Amount=12.25;r.Check(v);r.Check(v);
 Assert(rd.points==184&&s.Amount==0.25,"derived lab with BRP");
 Console.WriteLine("PASS: discovery, derived lab, background gates, restore, manual, foreground, thresholds, EC reserve, capacity and invalid values");
 }
}
}

using System;
using System.IO;
using UnityEngine;
using KSP.UI.Screens;
namespace AutoLabRelay {
public sealed partial class Relay {
    ApplicationLauncherButton button;
    Texture2D icon;
    bool visible,hidden;
    Rect rect=new Rect(45,100,462,337);
    Vector2 scroll;
    string path,notice="";
    const string Lock="AutoLabRelay.UI";
    void Start(){
        if(!Scene())return;
        path=Path.Combine(Path.GetDirectoryName(typeof(Relay).Assembly.Location),"PluginData/settings.cfg");
        try{
            if(File.Exists(path)){
                var c=ConfigNode.Load(path);
                bool value;int n;
                if(bool.TryParse(c.GetValue("enabled"),out value))run=value;
                if(bool.TryParse(c.GetValue("background"),out value))background=value;
                if(int.TryParse(c.GetValue("threshold"),out n))threshold=Math.Max(1,Math.Min(5000,n));
            }
        }catch(Exception e){run=false;notice="配置读取失败，已暂停";Debug.LogError(e);}
        next=Time.realtimeSinceStartup+6;
        GameEvents.onHideUI.Add(Hide);
        GameEvents.onShowUI.Add(Show);
        Debug.Log("[AutoLabRelay] 1.0 loaded "+HighLogic.LoadedScene);
    }
    void Hide(){hidden=true;Unlock();}
    void Show(){hidden=false;}
    void Save(){
        next=0;
        try{
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            var c=new ConfigNode();c.AddValue("enabled",run);c.AddValue("background",background);c.AddValue("threshold",threshold);
            c.Save(path);notice="";
        }catch(Exception e){notice="设置仅本次有效";Debug.LogError(e);}
    }
    void Toolbar(){
        if(button!=null||!ApplicationLauncher.Ready||ApplicationLauncher.Instance==null)return;
        if(!icon){
            icon=new Texture2D(38,38,TextureFormat.RGBA32,false);
            for(int y=0;y<38;y++)for(int x=0;x<38;x++){
                int d=Math.Abs(x-15);
                bool flask=(y>=5&&y<=18&&d<=14-y/2)||(y>=19&&y<=28&&d<=4)||(y==29&&d<7);
                bool arrow=x>=24&&x<=36&&((y>=22&&y<=34&&Math.Abs(x-30)<=1)||(y>=28&&y<=34&&Math.Abs(x-30)==34-y));
                icon.SetPixel(x,y,arrow?Color.white:flask?(y<15?new Color(.24f,.91f,.82f):Color.white):new Color(.04f,.14f,.21f,.94f));
            }icon.Apply();
        }
        button=ApplicationLauncher.Instance.AddModApplication(()=>visible=true,Close,null,null,null,null,
         ApplicationLauncher.AppScenes.FLIGHT|ApplicationLauncher.AppScenes.MAPVIEW|ApplicationLauncher.AppScenes.SPACECENTER|ApplicationLauncher.AppScenes.TRACKSTATION,icon);
    }
    void Close(){visible=false;Unlock();}
    bool locked;
    void Unlock(){if(locked){InputLockManager.RemoveControlLock(Lock);locked=false;}}
    void OnDestroy(){
        GameEvents.onHideUI.Remove(Hide);GameEvents.onShowUI.Remove(Show);
        Unlock();
        if(button!=null&&ApplicationLauncher.Instance!=null)ApplicationLauncher.Instance.RemoveModApplication(button);
        if(icon)Destroy(icon);
    }
    void OnGUI(){
        if(!visible||hidden||!Scene()){Unlock();return;}
        var skin=GUI.skin;GUI.skin=HighLogic.Skin;
        try{
            rect=GUI.Window(GetInstanceID(),rect,Draw,"实验室  /  科研回传");
            rect.x=Mathf.Clamp(rect.x,0,Math.Max(0,Screen.width-rect.width));
            rect.y=Mathf.Clamp(rect.y,0,Math.Max(0,Screen.height-rect.height));
            if(rect.Contains(new Vector2(Input.mousePosition.x,Screen.height-Input.mousePosition.y))&&visible){
                if(!locked){InputLockManager.SetControlLock(ControlTypes.CAMERACONTROLS|ControlTypes.MAP_UI|ControlTypes.KSC_FACILITIES|ControlTypes.TARGETING,Lock);locked=true;}
            }else Unlock();
        }finally{GUI.skin=skin;}
    }
    void Draw(int id){
        if(GUI.Button(new Rect(420,2,34,24),"×")){if(button!=null)button.SetFalse();Close();}
        if(GUI.Button(new Rect(15,36,209,31),run?"自动回传  ·  开":"自动回传  ·  关")){run=!run;Save();}
        if(GUI.Button(new Rect(235,36,210,31),background?"后台回传  ·  开":"后台回传  ·  关")){background=!background;Save();}
        GUI.Label(new Rect(17,78,139,26),"触发阈值   "+threshold);
        int[] options={1,10,50,100,250,500};
        for(int i=0;i<options.Length;i++){
            var old=GUI.backgroundColor;if(threshold==options[i])GUI.backgroundColor=Color.cyan;
            if(GUI.Button(new Rect(153+i*49,75,47,29),options[i].ToString())){threshold=options[i];Save();}
            GUI.backgroundColor=old;
        }
        GUI.Label(new Rect(18,111,430,25),"每批最多 100 点   ·   保留 10% 电量   ·   每 5 秒检查");
        GUI.Box(new Rect(13,139,434,140),"");
        scroll=GUI.BeginScrollView(new Rect(17,142,426,132),scroll,new Rect(0,0,400,Math.Max(132,rows.Count*30)));
        if(rows.Count==0)GUI.Label(new Rect(7,10,385,30),"等待实验室数据…");
        for(int i=0;i<rows.Count;i++)GUI.Label(new Rect(6,i*30,394,29),rows[i]);
        GUI.EndScrollView();
        GUI.Label(new Rect(18,285,426,45),notice!=""?notice:last!=""?"上次  "+last:"只回传已产出的科研点，实验数据留在舱内。");
        GUI.DragWindow(new Rect(0,0,414,30));
    }
}
}

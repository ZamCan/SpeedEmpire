using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace SpeedEmpire.Coastal
{
    public sealed class CoastalInterface : MonoBehaviour
    {
        static readonly Color Paper=new Color32(245,241,225,255),Ink=new Color32(18,32,35,242),Panel=new Color32(23,43,47,218),
            Gold=new Color32(239,188,92,255),Muted=new Color32(185,207,202,255);
        RectTransform safe,page;
        Font font;CoastalRaceGame game;
        Text standing,lap,speed,clock,call,center;
        RectTransform charge;
        static readonly Vector2 TL=new Vector2(0,1),TR=new Vector2(1,1),BL=Vector2.zero,BR=Vector2.right,Mid=new Vector2(.5f,.5f);
        public void Initialize(CoastalRaceGame owner)
        {
            game=owner;font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            var canvas=new GameObject("Interface",typeof(RectTransform),typeof(Canvas),typeof(CanvasScaler),typeof(GraphicRaycaster));
            canvas.transform.SetParent(transform,false);canvas.GetComponent<Canvas>().renderMode=RenderMode.ScreenSpaceOverlay;
            var scaler=canvas.GetComponent<CanvasScaler>();scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution=new Vector2(1060,600);scaler.screenMatchMode=CanvasScaler.ScreenMatchMode.Expand;
            safe=Stretch(canvas.transform,"Safe area");safe.gameObject.AddComponent<ScreenSafeArea>().Refresh();
            if(EventSystem.current==null)new GameObject("Input events",typeof(EventSystem),typeof(StandaloneInputModule)).transform.SetParent(transform,false);
        }
        static RectTransform Stretch(Transform parent,string name)
        {
            var r=new GameObject(name,typeof(RectTransform)).GetComponent<RectTransform>();r.SetParent(parent,false);
            r.anchorMin=Vector2.zero;r.anchorMax=Vector2.one;r.offsetMin=r.offsetMax=Vector2.zero;return r;
        }
        static RectTransform Rect(Transform parent,string name,Vector2 anchor,float x,float y,float w,float h)
        {
            var r=new GameObject(name,typeof(RectTransform)).GetComponent<RectTransform>();r.SetParent(parent,false);
            r.anchorMin=r.anchorMax=r.pivot=anchor;r.anchoredPosition=new Vector2(x,y);r.sizeDelta=new Vector2(w,h);return r;
        }
        static Image Fill(RectTransform r,Color color,bool hit=false)
        {var img=r.gameObject.AddComponent<Image>();img.color=color;img.raycastTarget=hit;return img;}
        Text Type(RectTransform r,string words,int size,Color color,TextAnchor align=TextAnchor.MiddleLeft,bool bold=false)
        {
            var t=r.gameObject.AddComponent<Text>();t.font=font;t.text=words;t.fontSize=size;t.color=color;t.alignment=align;
            t.fontStyle=bold?FontStyle.Bold:FontStyle.Normal;t.raycastTarget=false;t.horizontalOverflow=HorizontalWrapMode.Wrap;
            t.verticalOverflow=VerticalWrapMode.Truncate;return t;
        }
        Text Label(Transform p,Vector2 anchor,float x,float y,float w,float h,string words,int size,Color color,bool bold=false,TextAnchor align=TextAnchor.MiddleLeft)
            =>Type(Rect(p,words,anchor,x,y,w,h),words,size,color,align,bold);
        void NewPage(string title)
        {
            if(page!=null){page.gameObject.SetActive(false);Destroy(page.gameObject);}
            page=Stretch(safe,title);HoldDriveButton.ResetAll();standing=lap=speed=clock=call=center=null;
        }
        RectTransform Button(Transform parent,Vector2 anchor,float x,float y,float w,float h,string title,Action action,bool primary=false)
        {
            var r=Rect(parent,title,anchor,x,y,w,h);var img=Fill(r,primary?Gold:Panel,true);
            var btn=r.gameObject.AddComponent<Button>();btn.targetGraphic=img;btn.transition=Selectable.Transition.ColorTint;
            btn.onClick.AddListener(()=>action());Type(Stretch(r,"Label"),title,20,primary?Ink:Paper,TextAnchor.MiddleCenter,true);
            return r;
        }
        RectTransform Card(string title,int height)
        {
            var r=Rect(page,title,new Vector2(0,.5f),30,0,342,height);Fill(r,Ink);
            Fill(Rect(r,"Accent",TL,0,0,52,4),Gold);return r;
        }
        public void Menu()
        {
            NewPage("Home");var p=Card("SpeedEmpire",403);
            Label(p,TL,23,-21,295,33,"SPEED EMPIRE",25,Paper,true);
            Label(p,TL,23,-85,295,52,game.Stage.Course.Data.title,37,Paper,true);
            Label(p,TL,25,-139,295,35,game.CourseSummary,16,Muted);
            Button(p,TL,23,-191,145,51,"Race",()=>game.Begin(false),true);
            Button(p,TL,178,-191,141,51,"Free drive",()=>game.Begin(true));
            Button(p,TL,23,-256,143,44,"‹   Course",()=>game.BrowseCourse(-1));
            Button(p,TL,177,-256,142,44,"Course   ›",()=>game.BrowseCourse(1));
            Button(p,TL,23,-322,143,48,"Garage",()=>game.OpenGarage());
            Button(p,TL,177,-322,142,48,"Settings",()=>game.OpenSettings());
        }
        public void Garage(int id,string feedback)
        {
            NewPage("Garage");var p=Card("Garage",458);var profile=game.Profile;
            Label(p,TL,23,-18,297,32,"GARAGE",22,Gold,true);Label(p,TL,23,-61,297,45,CoastalRaceGame.Cars[id],34,Paper,true);
            int level=profile.EngineLevel(id);
            Label(p,TL,23,-115,295,57,"Engine "+level+" / 3     •     "+profile.GetPlayerData().coins.ToString("N0")+" credits",17,Muted);
            Button(p,TL,23,-187,142,44,"‹   Previous",()=>game.BrowseCar(-1));
            Button(p,TL,177,-187,142,44,"Next   ›",()=>game.BrowseCar(1));
            bool owned=profile.IsCarUnlocked(id);
            Button(p,TL,23,-244,296,46,owned?(id==profile.GetPlayerData().selectedCar?"Selected":"Select car"):"Buy   "+game.Price(id).ToString("N0"),()=>game.PickCar(),true);
            if(owned && level<3)Button(p,TL,23,-300,296,44,"Tune engine   "+profile.EnginePrice(id).ToString("N0"),()=>game.TuneCar());
            Label(p,TL,23,-350,298,43,feedback,16,Muted);
            Button(p,TL,23,-395,296,43,"Back",game.Home);
        }
        public void Settings()
        {
            NewPage("Settings");var p=Card("Settings",506);Label(p,TL,23,-17,298,39,"Driving settings",28,Paper,true);
            string[] titles={game.Auto?"Throttle     Automatic":"Throttle     Manual",game.Left?"Controls     Left-handed":"Controls     Right-handed",
                game.Steady?"Camera     Steady":"Camera     Dynamic",game.Low?"Graphics     Low  /  30 fps":"Graphics     High  /  60 fps",
                "Effects     "+game.EffectsPercent+"%","Music     "+game.MusicPercent+"%"};
            for(int i=0;i<titles.Length;i++){int row=i;Button(p,TL,23,-70-i*57,296,47,titles[i],()=>game.Toggle(row));}
            Button(p,TL,23,-430,143,48,"Back",game.Home,true);
            Button(p,TL,177,-430,142,48,"Credits",game.OpenCredits);
        }
        public void Credits()
        {
            NewPage("Credits");var p=Card("Credits",404);
            Label(p,TL,23,-20,298,42,"Asset credits",30,Paper,true);
            Label(p,TL,23,-75,298,113,"Car Concept by Eric Chadwick, © 2024 Darmstadt Graphics Group GmbH. Body and wheels adapted for SpeedEmpire.",18,Muted);
            Label(p,TL,23,-193,296,63,"Asphalt 001 by ambientCG (CC0). Port and track assets by SpeedEmpire.",16,Paper);
            Button(p,TL,23,-268,142,43,"Car source",()=>Application.OpenURL("https://github.com/KhronosGroup/glTF-Sample-Assets/tree/main/Models/CarConcept"));
            Button(p,TL,177,-268,142,43,"CC BY 4.0",()=>Application.OpenURL("https://creativecommons.org/licenses/by/4.0/"));
            Button(p,TL,23,-331,296,45,"Back to settings",game.OpenSettings,true);
        }
        void Hold(Vector2 anchor,float x,float y,float w,string title,float steer,bool gas,bool nitro,bool brake=false)
        {
            var r=Rect(page,title,anchor,x,y,w,66);Fill(r,nitro?Gold:Panel,true);
            r.gameObject.AddComponent<HoldDriveButton>().Configure(steer,gas,nitro,brake);
            Type(Stretch(r,"Label"),title,steer!=0?34:20,nitro?Ink:Paper,TextAnchor.MiddleCenter,true);
        }
        public void Driving(bool practice)
        {
            NewPage("In car");var tile=Rect(page,"Event",TL,17,-15,259,76);Fill(tile,Panel);
            standing=Label(tile,TL,13,-3,231,38,practice?"FREE DRIVE":"",25,Paper,true);
            lap=Label(tile,TL,13,-42,231,25,"",15,Muted);
            Button(page,TR,-16,-15,87,48,"Pause",game.Pause);
            Button(page,TR,-111,-15,96,48,"Recover",game.ResetPlayer);
            if(practice)Button(page,TR,-215,-15,80,48,game.Parked?"Drive":"Park",game.TogglePark);
            var meter=Rect(page,"Instruments",new Vector2(.5f,0),0,13,197,69);Fill(meter,Panel);
            speed=Label(meter,TL,12,-1,173,40,"",28,Paper,true,TextAnchor.MiddleCenter);
            var rail=Rect(meter,"Boost capacity",BL,13,13,171,7);Fill(rail,Ink);
            charge=Rect(rail,"Boost reserve",BL,0,0,171,7);Fill(charge,Gold);
            clock=Label(page,TL,31,-96,250,36,"",18,Paper,true);
            call=Label(page,new Vector2(.5f,1),0,-24,520,47,"",21,Paper,true,TextAnchor.MiddleCenter);
            center=Label(page,Mid,0,27,420,118,"",75,Paper,true,TextAnchor.MiddleCenter);
            Vector2 steer=game.Left?BR:BL,pedal=game.Left?BL:BR;float a=game.Left?-1:1;
            Hold(steer,a*18,16,78,game.Left?"›":"‹",game.Left?1:-1,false,false);
            Hold(steer,a*103,16,78,game.Left?"‹":"›",game.Left?-1:1,false,false);
            Hold(pedal,-a*18,16,91,"Boost",0,false,true);
            Hold(pedal,-a*117,16,89,"Brake",0,false,false,true);
            if(!practice && !game.Auto)Hold(pedal,-a*18,91,91,"Gas",0,true,false);
        }
        public void Telemetry(bool practice,int place,int racers,int current,int total,float seconds,float velocity,float reserve,string cue,string countdown)
        {
            if(standing==null)return;
            standing.text=practice?"FREE DRIVE":place+" / "+racers;lap.text=practice?game.Stage.Course.Data.title:"LAP  "+current+" / "+total;
            speed.text=Mathf.RoundToInt(velocity*3.6f)+" km/h";charge.sizeDelta=new Vector2(171*reserve,7);
            clock.text=practice?"":CoastalRaceGame.FormatTime(seconds);call.text=cue;center.text=countdown;
        }
        public void Paused()
        {
            NewPage("Pause");var p=Card("Pause",288);Label(p,TL,24,-18,295,46,"Paused",32,Paper,true);
            Button(p,TL,23,-81,296,49,"Resume",game.Resume,true);Button(p,TL,23,-144,296,46,"Restart",game.Retry);
            Button(p,TL,23,-207,296,46,"Return to harbor",game.Home);
        }
        public void Result(int place,int total,float seconds,int credits)
        {
            NewPage("Results");var p=Card("Results",333);
            Label(p,TL,23,-17,296,33,game.Stage.Course.Data.title,21,Gold,true);
            Label(p,TL,23,-64,296,56,"Finished  "+place+" / "+total,34,Paper,true);
            Label(p,TL,23,-127,296,60,CoastalRaceGame.FormatTime(seconds)+"     •     +"+credits+" credits",21,Paper);
            Button(p,TL,23,-200,296,48,"Race again",game.Retry,true);Button(p,TL,23,-264,296,45,"Return to harbor",game.Home);
        }
    }
}

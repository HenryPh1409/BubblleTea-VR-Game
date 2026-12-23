using UnityEngine;
using UnityEngine.UI;

namespace MoriTeaV8 {
    // The same ticket is rendered on a stereo world canvas in VR and on a
    // reference-resolution screen canvas for keyboard demonstrations.
    public sealed class MoriHud : MonoBehaviour {
        static Color C(string rgb){Color c;ColorUtility.TryParseHtmlString("#"+rgb,out c);return c;}
        readonly Color ink=C("153F35"),cream=C("FFFCED"),mint=C("BDEBD5"),green=C("1A6851"),orange=C("FFCF5E"),muted=C("497461");
        Canvas canvas;
        RectTransform sheet,caption,clockPanel,mixPanel;
        Text timeLabel,mixLabel;
        Image timerFill;
        readonly Image[] meter=new Image[MoriShakeCycle.Target];
        Text guest,drink,sub,quote,tip,keys;
        Image bar;
        readonly Text[] rows=new Text[8];
        readonly Image[] strips=new Image[8];
        Material overlay;
        Font font;
        bool xr;
        bool sheetVisible=true;
        RectTransform wallet,store,panel;
        Text title,balance,info,queue,coins,goal;
        readonly Image[] buttons=new Image[10];
        readonly Text[] choices=new Text[10];
        Sprite round;
        Texture2D atlas;
        void RoundedEdges(){
            if(round)return;
            atlas=new Texture2D(48,48,TextureFormat.RGBA32,false);
            atlas.wrapMode=TextureWrapMode.Clamp;
            for(int x=0;x<48;x++)for(int y=0;y<48;y++){
                var d=new Vector2(Mathf.Max(0,Mathf.Abs(x-23.5f)-7.5f),Mathf.Max(0,Mathf.Abs(y-23.5f)-7.5f));
                atlas.SetPixel(x,y,new Color(1,1,1,Mathf.Clamp01(15.8f-d.magnitude)));
            }
            atlas.Apply();
            round=Sprite.Create(atlas,new Rect(0,0,48,48),new Vector2(.5f,.5f),100,0,SpriteMeshType.FullRect,new Vector4(18,18,18,18));
        }
        RectTransform root;
        RectTransform Node(RectTransform parent,string n,float x,float y,float w,float h){
            var tr=(RectTransform)new GameObject(n,typeof(RectTransform)).transform;
            tr.SetParent(parent,false);tr.sizeDelta=new Vector2(w,h);
            tr.anchoredPosition=new Vector2(x,y);return tr;
        }
        Image Box(RectTransform p,string n,float x,float y,float w,float h,Color c){
            var box=Node(p,n,x,y,w,h).gameObject.AddComponent<Image>();
            if(h>15){box.sprite=round;box.type=Image.Type.Sliced;}box.color=c;box.raycastTarget=false;
            if(xr && overlay)box.material=overlay;
            return box;
        }
        Text Type(RectTransform p,string n,float x,float y,float w,float h,int size,Color c,bool center=false){
            var t=Node(p,n,x,y,w,h).gameObject.AddComponent<Text>();
            t.font=font;t.fontSize=size;t.fontStyle=FontStyle.Bold;t.color=c;
            t.alignment=center?TextAnchor.MiddleCenter:TextAnchor.MiddleLeft;
            t.supportRichText=false;t.raycastTarget=false;
            t.resizeTextForBestFit=true;t.resizeTextMinSize=13;t.resizeTextMaxSize=size;
            if(xr && overlay)t.material=overlay;return t;
        }
        public void Build(Transform head,bool headset){
            if(root){root.gameObject.SetActive(false);Destroy(root.gameObject);}
            xr=headset;RoundedEdges();
            font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            var sh=Resources.Load<Shader>("MoriCastV8/Ticket");
            if(sh&&!overlay)overlay=new Material(sh);
            root=(RectTransform)new GameObject("MORI   /   Service HUD",typeof(RectTransform),typeof(Canvas)).transform;
            canvas=root.GetComponent<Canvas>();
            if(xr){
                canvas.renderMode=RenderMode.WorldSpace;canvas.worldCamera=head.GetComponent<Camera>();
                root.SetParent(head,false);root.sizeDelta=new Vector2(1440,960);
                root.localScale=Vector3.one*.00135f;root.localPosition=new Vector3(0,0,1.18f);
                canvas.sortingOrder=80;
            }else{
                canvas.renderMode=RenderMode.ScreenSpaceOverlay;
                var scale=root.gameObject.AddComponent<CanvasScaler>();scale.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;
                scale.referenceResolution=new Vector2(1440,900);scale.matchWidthOrHeight=1;
            }
            sheet=Box(root,"Left ticket",xr?-460:0,xr?-24:0,316,516,cream).rectTransform;
            if(xr)sheet.localRotation=Quaternion.Euler(0,-23,0);
            else{sheet.anchorMin=sheet.anchorMax=new Vector2(0,1);sheet.anchoredPosition=new Vector2(190,-380);}
            Box(sheet,"Receipt",0,193,308,122,green);
            guest=Type(sheet,"Customer",0,223,270,34,19,mint);
            drink=Type(sheet,"Order",0,188,270,40,28,cream);
            sub=Type(sheet,"Size and topping",0,155,270,26,18,orange);
            for(int i=0;i<8;i++){
                float y=103-i*40;
                strips[i]=Box(sheet,"Step "+i,0,y,286,37,cream);
                rows[i]=Type(strips[i].rectTransform,"Name",0,0,265,37,21,ink);
            }
            Box(sheet,"Track",0,-205,272,6,C("D8E4D7"));
            bar=Box(sheet,"Progress",-136,-205,0,6,green);bar.rectTransform.pivot=new Vector2(0,.5f);
            queue=Type(sheet,"Waiting area",0,-232,274,36,19,green,true);
            store=Box(root,"Level",xr?-418:0,xr?301:0,330,78,ink).rectTransform;
            wallet=Box(root,"Upgrades",xr?395:0,xr?301:0,304,78,orange).rectTransform;
            if(!xr){
                store.anchorMin=store.anchorMax=new Vector2(0,1);store.anchoredPosition=new Vector2(197,-66);
                wallet.anchorMin=wallet.anchorMax=new Vector2(1,1);wallet.anchoredPosition=new Vector2(-182,-66);
            }
            goal=Type(store,"Goal",0,0,302,68,22,cream,true);
            coins=Type(wallet,"Wallet",0,0,282,68,23,ink,true);
            clockPanel=Box(root,"Shift timer",0,xr?301:384,420,78,ink).rectTransform;
            timeLabel=Type(clockPanel,"Challenge",0,5,393,55,21,cream,true);
            Box(clockPanel,"Track",0,-27,384,6,muted);
            timerFill=Box(clockPanel,"Time remaining",-192,-27,384,6,mint);
            timerFill.rectTransform.pivot=new Vector2(0,.5f);
            mixPanel=Box(root,"Hand shake",0,xr?-210:-218,392,94,cream).rectTransform;
            mixLabel=Type(mixPanel,"Shake count",0,16,364,39,24,ink,true);
            for(int k=0;k<meter.Length;k++)
                meter[k]=Box(mixPanel,"Shake "+(k+1),-154+44*k,-20,40,15,mint);
            caption=Box(root,"Conversation",xr?348:0,xr?78:0,346,166,cream).rectTransform;
            if(!xr){caption.anchorMin=caption.anchorMax=new Vector2(1,1);caption.anchoredPosition=new Vector2(-205,-246);}
            else caption.localRotation=Quaternion.Euler(0,21,0);
            quote=Type(caption,"Speech",0,0,305,142,23,ink,true);
            var actionPanel=Box(root,"Action",0,xr?-310:-352,610,68,ink);
            tip=Type(actionPanel.rectTransform,"Action",0,0,575,61,23,cream,true);
            if(!xr){
                var h=Box(root,"Controls",0,-415,818,38,green);
                keys=Type(h.rectTransform,"Desktop",0,0,788,34,17,cream,true);
                keys.text="1-9 / 0  Go to station     E  Use     Right drag  Look     R  Retry     U  Upgrades     L  Levels";
            }
            sheetVisible=true;
            panel=Box(root,"Management",0,0,735,718,cream).rectTransform;
            var banner=Box(panel,"Header",0,298,721,108,ink);
            title=Type(banner.rectTransform,"Title",0,18,677,45,32,cream,true);
            balance=Type(banner.rectTransform,"Balance",0,-23,676,33,23,orange,true);
            info=Type(panel,"Info",0,210,685,55,22,green,true);
            for(int j=0;j<buttons.Length;j++){
                buttons[j]=Box(panel,"Choice "+j,0,155-48*j,673,44,mint);
                choices[j]=Type(buttons[j].rectTransform,"Label",0,0,641,43,22,ink,true);
            }
            var foot=Type(panel,"Navigation",0,-323,698,46,18,muted,true);
            foot.text=xr?"Stick or left pinch    Move      /      A or right pinch    Select":"Click a row or use Up / Down and Enter      /      Esc    Back";
            panel.gameObject.SetActive(false);
        }
        public void Toggle(){sheetVisible=!sheetVisible;}
        public int Hit(Vector2 mouse,bool menu){
            if(xr)return -1;
            if(menu){
                for(int i=0;i<buttons.Length;i++)
                    if(buttons[i].gameObject.activeInHierarchy && RectTransformUtility.RectangleContainsScreenPoint(buttons[i].rectTransform,mouse))return i;
                return -1;
            }
            if(RectTransformUtility.RectangleContainsScreenPoint(wallet,mouse))return 10;
            if(RectTransformUtility.RectangleContainsScreenPoint(store,mouse))return 11;
            if(sheetVisible)for(int i=0;i<8;i++)
                if(strips[i].gameObject.activeInHierarchy && RectTransformUtility.RectangleContainsScreenPoint(strips[i].rectTransform,mouse))return 20+i;
            return -1;
        }
        public void Draw(MoriOrder order,string prompt,bool visible,MoriMenu menu=null){
            if(!root)return;
            if(root.gameObject.activeSelf!=visible)root.gameObject.SetActive(visible);
            if(!visible)return;
            bool show=menu!=null&&menu.Open;
            var c=order.Career;
            bool career=c!=null&&!order.Training;
            panel.gameObject.SetActive(show);sheet.gameObject.SetActive(!show&&sheetVisible);
            store.gameObject.SetActive(!show&&career);wallet.gameObject.SetActive(!show&&career);
            tip.transform.parent.gameObject.SetActive(!show);
            if(keys)keys.transform.parent.gameObject.SetActive(!show);
            clockPanel.gameObject.SetActive(!show&&career);
            bool mixing=!show&&(order.Cycle.Running||order.ReadyToShake||
                (order.shaken&&!order.Cycle.Sealing&&!order.sealedCup));
            mixPanel.gameObject.SetActive(mixing);
            if(mixing){
                int count=order.Cycle.Count;
                mixLabel.text=(order.shaken?"Ready to seal!":"Shake by hand")+"     "+count+" / "+meter.Length;
                for(int k=0;k<meter.Length;k++)
                    meter[k].color=k<count?green:k<order.Cycle.Progress*meter.Length?orange:mint;
            }
            if(show){
                caption.gameObject.SetActive(false);title.text=menu.Heading;
                balance.text=MoriCareer.Names[c.District]+"    /    "+c.cash+" coins";
                info.text=menu.Description;
                for(int i=0;i<buttons.Length;i++){
                    buttons[i].gameObject.SetActive(i<menu.Count);
                    if(i>=menu.Count)continue;
                    bool highlight=i==menu.Selected;
                    buttons[i].rectTransform.anchoredPosition=new Vector2(0,155-48*i-(10-menu.Count)*20);
                    choices[i].text=(highlight?">   ":"")+menu.Rows[i];
                    buttons[i].color=highlight?orange:mint;
                }
                return;
            }
            if(career){
                goal.text="Level "+c.level+"    /    "+MoriCareer.Titles[c.level-1]+"\n"+MoriCareer.Names[c.District]+"    "+c.Progress;
                coins.text=c.cash+" coins\n"+(xr?"Y   /   Upgrades":"U   /   Upgrades");
                bool sprint=c.level==4&&!order.delivered;
                string detail=c.Met?"Goal met! Keep serving until 0:00":MoriCareer.Goals[c.level-1];
                string suffix=!c.started?"   /   Accept to start":sprint?"    /    Ticket "+Mathf.CeilToInt(c.patience)+"s":"";
                timeLabel.text=MoriCareer.Clock(c.remaining)+suffix+"\n"+detail;
                bool low=c.remaining<=15||(sprint&&c.patience<=10);
                timeLabel.color=low?orange:cream;
                timerFill.color=low?orange:mint;
                timerFill.rectTransform.sizeDelta=new Vector2(384*c.remaining/MoriCareer.Seconds[c.level-1],6);
                queue.text=order.FirstHalf?"Next cup   /   "+MoriOrder.Drinks[c.GuestAt(order.TicketId+1)]:
                    c.Line(order.TicketId)+" waiting     /     "+c.sold+" sold";
            }else queue.text="Practice   /   No earnings";
            guest.text=order.Customer.ToUpperInvariant()+(order.Double?(order.FirstHalf?"   Cup 1/2":"   Cup 2/2"):"")+
                (career?"   /   "+(order.LastPayment>0?order.LastPayment:c.Price(order.index))+" coins":"");
            drink.text=order.Ticket;sub.text=(order.Large?"L  /  ":"M  /  ")+order.Fruit+(order.NeedIce?"  /  Iced":"  /  No ice");
            int s=order.Step;
            for(int i=0;i<8;i++){
                bool used=i<order.Total;
                strips[i].gameObject.SetActive(used);
                if(!used)continue;
                bool current=i==s;
                strips[i].color=current?orange:cream;
                rows[i].color=i<s?muted:ink;
                rows[i].text=(i<s?"[x] ":current?">   ":"     ")+(order.Station(i)+1).ToString("00")+"   "+order.Row(i);
            }
            float part=order.Cycle.Sealing?1-order.Cycle.Remaining/order.Cycle.Duration:
                order.Animating?order.actionTime/order.actionLength:order.Cycle.Running?order.Cycle.Progress:0;
            bar.rectTransform.sizeDelta=new Vector2(272*(s+part)/order.Total,6);
            string line=order.Dialogue;
            if(line!="")line=order.Customer+"\n"+line;
            if(order.LastPayment>0&&order.State==MoriOrder.Phase.Handoff)line="+"+order.LastPayment+" coins\n"+line;
            if(order.Cycle.Sealing)line="SEALING\n"+(Mathf.CeilToInt(order.Cycle.Remaining*10)/10f).ToString("0.0")+" s";
            caption.gameObject.SetActive(line!="");
            quote.text=line;tip.text=prompt;
        }
        void OnDestroy(){
            if(root)Destroy(root.gameObject);if(overlay)Destroy(overlay);
            if(round)Destroy(round);if(atlas)Destroy(atlas);
        }
    }
}

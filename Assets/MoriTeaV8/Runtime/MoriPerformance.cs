using System.Collections.Generic;
using UnityEngine;

namespace MoriTeaV8 {
    // Stage coordinates are local to the shop. Reuse each mesh for both arms
    // and all pieces of the same topping. No physics colliders on visual props.
    public sealed class MoriPerformance : MonoBehaviour {
        readonly Dictionary<string,Mesh> meshes=new Dictionary<string,Mesh>();
        readonly Transform[] tables=new Transform[3],people=new Transform[3],smiles=new Transform[3];
        readonly Transform[,] limbs=new Transform[3,6];
        readonly Transform[] splash=new Transform[12];
        float pulse=-10;
        int liquid=-1;
        readonly int[] seated={-1,-1,-1};
        Transform jar,garden,lights;
        Transform stage,body,face,eyes,mouth,hold,tea,flow,stamp,film,panel;
        readonly Transform[] digits=new Transform[3];
        int shownTime=-1;
        readonly Transform[] arms=new Transform[2],forearms=new Transform[2],palms=new Transform[2],bits=new Transform[10],cups=new Transform[3];
        int actor=-1,flavor=-1;
        MoriShop shop;
        MoriOrder order;
        Material paint;
        public void Init(MoriShop s,MoriOrder o,GameObject mango,GameObject berry){
            shop=s;order=o;paint=s.zones[0].equipment.sharedMaterial;
            stage=new GameObject("Customer and preparation").transform;
            stage.SetParent(s.transform,false);
            cups[0]=s.finishedCup.transform;cups[1]=mango.transform;cups[2]=berry.transform;
            foreach(var cup in cups)cup.gameObject.SetActive(false);
            for(int j=0;j<tables.Length;j++){
                tables[j]=Prop();Set(tables[j],"CafeTable");
                tables[j].localPosition=new Vector3(j==0?-1.675f:j==1?.78f:1.82f,0,-1.669f);
                people[j]=Prop();smiles[j]=Prop();
                people[j].localPosition=tables[j].localPosition+new Vector3(0,0,-.421f);
                for(int k=0;k<2;k++){
                    int sign=k==0?-1:1, b=k*3;
                    Vector3 origin=people[j].localPosition;
                    Vector3 shoulder=origin+new Vector3(.216f*sign,1.17f,0);
                    Vector3 elbow=origin+new Vector3(.248f*sign,.916f,.076f);
                    Vector3 wrist=origin+new Vector3(.135f*sign,.84f,.26f);
                    Bone(limbs[j,b]=Prop(),shoulder,elbow,.28f);
                    Bone(limbs[j,b+1]=Prop(),elbow,wrist,.29f);
                    limbs[j,b+2]=Prop();limbs[j,b+2].localPosition=wrist;
                }
                smiles[j].localScale=Vector3.one*.94f;
            }
            shop.onShakePair.AddListener(Burst);
            for(int i=0;i<splash.Length;i++){
                splash[i]=Prop();Set(splash[i],i%2==1?"Foam":"Bubble");Show(splash[i],false);
            }
            jar=Prop();Set(jar,"TipJar");jar.localPosition=new Vector3(-.872f,.903f,-.784f);
            garden=Prop();Set(garden,"Garden");lights=Prop();Set(lights,"Twilight");
            body=Prop();face=Prop();eyes=Prop(face);mouth=Prop(face);
            for(int i=0;i<2;i++){arms[i]=Prop();forearms[i]=Prop();palms[i]=Prop();}
            panel=Prop();Set(panel,"Panel");panel.localPosition=new Vector3(.475f,1.335f,-.508f);
            for(int i=0;i<3;i++){
                digits[i]=Prop(panel);
                digits[i].localPosition=new Vector3(i==0?.13f:i==1?.068f:-.02f,0,.016f);
            }
            hold=Prop();tea=Prop();flow=Prop();stamp=Prop();film=Prop();
            Set(hold,"Empty");Set(tea,"Tea");Set(flow,"Pour");Set(stamp,"Stamp");Set(film,"Film");
            for(int i=0;i<bits.Length;i++)bits[i]=Prop();
        }
        Transform Prop(Transform parent=null){
            var g=new GameObject("Prop",typeof(MeshFilter),typeof(MeshRenderer));
            g.transform.SetParent(parent?parent:stage,false);
            g.GetComponent<MeshRenderer>().sharedMaterial=paint;
            return g.transform;
        }
        void Set(Transform t,string key){
            Mesh m;
            if(!meshes.TryGetValue(key,out m)){
                var source=Resources.Load<TextAsset>("MoriCastV8/"+key);
                m=MoriShape.Decode(source);meshes.Add(key,m);
            }
            t.name=key;t.GetComponent<MeshFilter>().sharedMesh=m;
        }
        void OnDestroy(){if(shop)shop.onShakePair.RemoveListener(Burst);foreach(var m in meshes.Values)if(m)Destroy(m);if(stage)Destroy(stage.gameObject);}
        static float Ease(float p){return Mathf.SmoothStep(0,1,Mathf.Clamp01(p));}
        static float Arc(float p){return 4*p*(1-p);}
        static void Show(Transform t,bool b){if(t.gameObject.activeSelf!=b)t.gameObject.SetActive(b);}
        static void Bone(Transform t,Vector3 a,Vector3 b,float len){
            t.localPosition=a;t.localRotation=Quaternion.FromToRotation(Vector3.down,b-a);
            t.localScale=new Vector3(1,(b-a).magnitude/len,1);
        }
        int palette=-1;
        void OnDisable(){Shader.SetGlobalFloat("_MoriV8District",0);palette=-1;}
        void Waiting(){
            var c=order.Career;bool show=c!=null&&!order.Training;
            if(palette!=order.Area){palette=order.Area;Shader.SetGlobalFloat("_MoriV8District",palette);}
            Show(jar,show&&c.jar);Show(garden,show&&c.District==1);Show(lights,show&&c.District==2);
            int waiting=show&&order.State!=MoriOrder.Phase.Complete?c.Line(order.TicketId):0;
            for(int j=0;j<tables.Length;j++){
                bool exists=show&&j<c.tables,occupied=j<waiting;
                Show(tables[j],exists);Show(people[j],occupied);Show(smiles[j],occupied);
                for(int i=0;i<6;i++)Show(limbs[j,i],occupied&&!exists);
                if(!occupied)continue;
                int who=c.LookForPerson(c.Person(order.TicketId)+1+j);
                int key=who+(exists?10:0);
                if(seated[j]!=key){
                    seated[j]=key;Set(people[j],who+(exists?"Seated":"Torso"));Set(smiles[j],who+"Smile");
                    if(!exists)for(int i=0;i<6;i++)Set(limbs[j,i],who+(i%3==0?"Sleeve":i%3==1?"Arm":"Hand"));
                }
                smiles[j].localPosition=people[j].localPosition+Vector3.up*((exists?1.359f:1.514f)+.007f*Mathf.Sin(2.1f*Time.time+j));
                smiles[j].localRotation=Quaternion.Euler(0,0,3.4f*Mathf.Sin(1.9f*Time.time+j));
            }
        }
        void Guest(){
            int id=order.index;
            if(actor!=order.Look){
                actor=order.Look;Set(body,actor+"Torso");Set(face,actor+"Head");Set(eyes,(actor%3)+"Eyes");Set(mouth,(actor%3)+"Mouth");
                for(int k=0;k<2;k++){Set(arms[k],actor+"Sleeve");Set(forearms[k],actor+"Arm");Set(palms[k],actor+"Hand");}
            }
            float t=Time.time,a=order.age;
            bool entering=order.State==MoriOrder.Phase.Greeting&&(!order.Double||order.FirstHalf);
            bool leaving=order.State==MoriOrder.Phase.Leaving;
            bool visible=order.State!=MoriOrder.Phase.Complete;
            float travel=leaving?Ease(a/MoriOrder.ExitTime):entering?1-Ease(a/.39f):0;
            float sway=.007f*Mathf.Sin(t*3f)+travel*.015f*Mathf.Sin(t*14);
            float offer=order.State==MoriOrder.Phase.Handoff?Ease((a-.06f)/.74f):order.delivered?1:0;
            float sip=order.State==MoriOrder.Phase.Taste?Mathf.Sin(Mathf.PI*Mathf.Clamp01(a/.72f)):0;
            float wave=entering?1-Ease((a-1.25f)/.48f):leaving?1:0;
            bool fromTable=entering && order.Career!=null && !order.Training && order.TicketId>0 && order.Career.tables>0;
            var root=new Vector3(-.475f+(fromTable?-1.2f:(leaving?-1:1)*1.62f)*travel,sway,-1.485f);
            Show(body,visible);Show(face,visible);body.localPosition=root;
            face.localPosition=root+new Vector3(0,1.515f,0);
            face.localRotation=Quaternion.Euler((order.State==MoriOrder.Phase.Review?7*Mathf.Sin(9*a):2*Mathf.Sin(t*2))-sip*8,4*Mathf.Sin(t),3*Mathf.Sin(t*1.7f));
            eyes.localPosition=new Vector3(0,-.015f,0);eyes.localScale=new Vector3(1,t%3.1f<.105f?.09f:1,1);
            mouth.localPosition=new Vector3(0,-.102f,.005f);
            mouth.localScale=new Vector3(1,order.Dialogue!="" && a<1.3f?1.65f+.75f*Mathf.Sin(t*19):1,1);
            var start=new Vector3(-.475f,.97f,-.8f);
            var cupPos=Vector3.Lerp(start,root+new Vector3(.12f-.097f*sip,1.04f,.335f-.018f*sip),offer)+Vector3.up*(.088f*Arc(offer)+.137f*sip);
            for(int i=0;i<3;i++){
                Show(cups[i],order.delivered && visible && id==i);
                if(order.delivered && i==id){
                    cups[i].localPosition=cupPos;
                    cups[i].localScale=Vector3.one*((order.Large?1:.85f)/(id==1?.85f:1f));
                    cups[i].localRotation=Quaternion.Euler(-sip*12,180,0);
                }
            }
            for(int i=0;i<2;i++){
                int sign=i*2-1;
                Show(arms[i],visible);Show(forearms[i],visible);Show(palms[i],visible);
                var shoulder=root+new Vector3(.213f*sign,1.168f,0);
                var hand=root+new Vector3(sign*.238f,.876f,.265f);
                if(i==0)hand=Vector3.Lerp(hand,root+new Vector3(-.38f+.065f*Mathf.Sin(t*10),1.49f,.14f),wave);
                if(order.delivered && i==1){
                    float reach=order.State==MoriOrder.Phase.Handoff?Ease(a/.55f):1;
                    hand=Vector3.Lerp(hand,cupPos+new Vector3(.086f,.107f,-.032f),reach);
                }
                Vector3 diff=hand-shoulder;
                var bend=Vector3.ProjectOnPlane(new Vector3(sign*.5f,-1,-.42f),diff).normalized;
                var elbow=(hand+shoulder)*.5f+bend*Mathf.Sqrt(Mathf.Max(.0001f,.285f*.285f-diff.sqrMagnitude*.25f));
                Bone(arms[i],shoulder,elbow,.28f);Bone(forearms[i],elbow,hand,.29f);
                palms[i].localPosition=hand;
                palms[i].localRotation=Quaternion.Euler(0,0,i==0?wave*20*Mathf.Sin(t*10):0);
            }
        }
        void TimePanel(bool visible){
            Show(panel,visible);
            if(!visible)return;
            int ticks=Mathf.Clamp(Mathf.CeilToInt(order.Cycle.Remaining*10),0,999);
            if(ticks==shownTime)return;
            shownTime=ticks;
            Show(digits[0],ticks>=100);
            if(ticks>=100)Set(digits[0],"Digit"+ticks/100);
            Set(digits[1],"Digit"+(ticks/10%10));
            Set(digits[2],"Digit"+(ticks%10));
        }
        void Prepare(){
            var cycle=order.Cycle;
            int id=order.action;
            bool active=id>=0;
            bool seal=cycle.Sealing;
            bool display=seal||(cycle.Sealed&&!order.delivered);
            Show(hold,active||display);Show(flow,false);Show(tea,false);Show(film,display&&cycle.Sealed);
            TimePanel(display);Show(stamp,seal);
            for(int i=0;i<bits.Length;i++)Show(bits[i],false);
            if(!active&&!display)return;
            if(liquid!=order.index){
                liquid=order.index;
                string suffix=liquid==0?"":liquid.ToString();
                Set(tea,"Tea"+suffix);Set(flow,"Pour"+suffix);
            }
            float scale=order.Large?1:.85f;
            hold.localScale=Vector3.one*scale;
            if(display){
                float q=seal?1-cycle.Remaining/cycle.Duration:1;
                float press=Ease(q*4)*(1-Ease((q-.73f)*4));
                var dock=new Vector3(.475f,1.05f,-.534f+.135f*Ease((q-.8f)*5));
                hold.localPosition=dock;film.localPosition=dock+Vector3.up*(.186f*scale);
                film.localScale=Vector3.one*scale;
                stamp.localPosition=dock+Vector3.up*(.31f-(.31f-.187f*scale-.037f)*press);
                stamp.localPosition+=Vector3.forward*.023f;
                Show(film,q>.64f);return;
            }
            float p=Mathf.Clamp01(order.actionTime/order.actionLength);
            float x=shop.transform.InverseTransformPoint(shop.zones[id].transform.position).x;
            var spot=new Vector3(x,1.018f,id==6?-.424f:1.772f);
            if(id<2){
                hold.localPosition=Vector3.Lerp(new Vector3(x,1.155f,2.05f),spot,Ease(p))+Vector3.up*(.25f*Arc(p));
                return;
            }
            if(id==2)spot.y=.92f;
            hold.localPosition=spot;
            Show(tea,p>.12f||id!=2);
            float fill=id==2?Ease((p-.11f)/.76f):1;
            tea.localPosition=spot+Vector3.up*(.188f*scale+.005f*fill);
            tea.localScale=Vector3.one*(scale*fill);
            if(id==2){
                Show(flow,p>.08f && p<.88f);
                flow.localPosition=spot+Vector3.up*.16f*scale;
                flow.localScale=new Vector3(.014f,1.23f-flow.localPosition.y,.014f);
                return;
            }
            if(flavor!=id){flavor=id;foreach(var b in bits)Set(b,"Drop"+(id-3));}
            for(int i=0;i<bits.Length;i++){
                float f=(p-.038f*i)/.59f;
                var b=bits[i];Show(b,f>=0 && f<=1);
                f=Mathf.Clamp01(f);
                var from=new Vector3(x+.115f*Mathf.Sin(i*4),id==6?1.205f:1.29f,id==6?-.79f:2.122f);
                b.localPosition=Vector3.Lerp(from,spot+new Vector3(.037f*Mathf.Cos(i),.146f*scale,.034f*Mathf.Sin(i)),f)+Vector3.up*(.185f*Arc(f));
                b.localRotation=Quaternion.Euler(f*210,47*i,f*145);
            }
        }
        void Burst(){pulse=Time.time;}
        void Bubbles(){
            float life=Mathf.Clamp01((Time.time-pulse)/.42f);
            bool draw=life<1&&order.Cycle.Count>0&&shop.shakerVessel;
            for(int i=0;i<splash.Length;i++){
                var b=splash[i];Show(b,draw);
                if(!draw)continue;
                float a=i*Mathf.PI/6+order.Cycle.Count*.86f,r=.094f+.17f*life;
                b.position=shop.shakerVessel.position+stage.TransformVector(new Vector3(
                    r*Mathf.Cos(a),.108f+r*Mathf.Sin(a)+.06f*life,.017f*Mathf.Cos(i)));
                b.localScale=Vector3.one*((1-life)*(i%2==1?.62f:.82f));
            }
        }
        void LateUpdate(){if(shop && order!=null){Waiting();Guest();Prepare();Bubbles();}}
    }
}

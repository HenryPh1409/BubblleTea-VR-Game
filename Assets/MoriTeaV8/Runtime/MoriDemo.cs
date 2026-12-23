using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif
#if ENABLE_VR || ENABLE_XR_MODULE || UNITY_2022_3_OR_NEWER
using UnityEngine.XR;
#endif
namespace MoriTeaV8 {
    // Demo-only input and recipes. The store prefab retains the mandatory
    // shake and seal sequence and exposes its events to other order systems.
    public sealed class MoriDemo : MonoBehaviour {
        public MoriShop shop;
        public Transform head;
        public bool startWithOverview=true;
        public bool practiceOnStart;
        MoriGrab grab;
        bool practicing;
        Vector2 pressPoint;
        Vector3 dock;
        void ShakePair(){ if(audioOut && !order.shaken)audioOut.PlayOneShot(good,.6f); }
        public GameObject storefront, mangoCup, berryCup;
        void ShakeReady()
        {
            feedback="Shake complete. Move to 09 SEAL.";
            messageUntil=Time.time+1.5f;
            if(audioOut)audioOut.PlayOneShot(good);
        }
        void ShakePractice()
        {
            if(testing)return;
            practicing=true;
            Begin();
            shop.ResetDrink();
            order.Practice();
            if(vr){
                transform.SetPositionAndRotation(new Vector3(shop.zones[7].transform.position.x,0,-.045f),Quaternion.Euler(0,180,0));
            }else Jump(7);
            if(shop.finishedCup)shop.finishedCup.SetActive(false);
            messageUntil=0;
        }
        AudioSource audioOut;
        AudioClip good, bad;
        AudioClip Tone(float hz)
        {
            int rate=24000;float[] samples=new float[3600];
            for(int n=0;n<samples.Length;n++)
            {
                float seconds=(float)n/rate;
                samples[n]=.12f*Mathf.Sin(hz*seconds*6.283185f)*Mathf.Min(1f,seconds*140f)*Mathf.Exp(-23f*seconds);
            }
            var clip=AudioClip.Create("Mori "+hz, samples.Length,1,rate,false);
            clip.SetData(samples,0);return clip;
        }
        void OnDestroy(){ if(shop){shop.onSealComplete.RemoveListener(SealReady);shop.onShakeComplete.RemoveListener(ShakeReady);shop.onShakePair.RemoveListener(ShakePair);} if(good)Destroy(good);if(bad)Destroy(bad); }
        readonly MoriOrder order=new MoriOrder();
        readonly string[] names={"Cup M","Cup L","Drink base","Pearls","Mango jelly","Strawberry boba","Ice","Shaker","Sealer","Pickup tray"};
        bool overview,vr,held;
        float yaw,pitch=24,turnReady,messageUntil;
        string feedback="";
        MoriHud hud;
        bool wasNext,wasToggle,wasReset;
        bool alignOnTrack;
        bool floorOrigin;
        void SealReady(){
            feedback="Sealed. Take the drink to 10.";messageUntil=Time.time+1.1f;
            if(audioOut)audioOut.PlayOneShot(good);
        }
        int last=-1;
        Vector3 priorMouse;
        bool wasLooking;
        bool IsXR(){
#if ENABLE_VR || ENABLE_XR_MODULE || UNITY_2022_3_OR_NEWER
            return XRSettings.isDeviceActive;
#else
            return false;
#endif
        }
        void Start(){
            audioOut=gameObject.AddComponent<AudioSource>();audioOut.playOnAwake=false;good=Tone(784);bad=Tone(233);
            career=MoriCareer.Load();
            if(!practiceOnStart)order.LoadCareer(career);
            menu=new MoriMenu(career,order);
            shop.DemoOrder=order;
            shop.onSealComplete.AddListener(SealReady);
            gameObject.AddComponent<MoriPerformance>().Init(shop,order,mangoCup,berryCup);
            hud=gameObject.AddComponent<MoriHud>();
            grab=shop.GetComponent<MoriGrab>();
            if(grab)grab.head=head;
            shop.onShakeComplete.AddListener(ShakeReady);
            shop.onShakePair.AddListener(ShakePair);
            vr=IsXR();
            hud.Build(head,vr);
            overview=startWithOverview&&!vr;
            if(storefront)storefront.SetActive(!overview);
            if(practiceOnStart)ShakePractice();
            else if(overview){transform.position=new Vector3(0,0,-5.47f);head.localPosition=new Vector3(0,3.774f,0);head.localRotation=Quaternion.Euler(23.8f,0,0);head.GetComponent<Camera>().fieldOfView=45;}
            else Begin();
        }
        void Begin(){
            overview=false;
            if(storefront)storefront.SetActive(true);
            transform.position=new Vector3(-1.425f,0,.70f);
            transform.rotation=Quaternion.identity;
            if(!vr) { Jump(9); }
            else {
                head.localPosition=new Vector3(0,1.60f,0);head.localRotation=Quaternion.identity;
                alignOnTrack=true;
                transform.SetPositionAndRotation(new Vector3(-.475f,0,.12f),Quaternion.Euler(0,180,0));
            }
        }
        // Moving the origin preserves the tracked camera offset. A short press
        // takes a seated player to the next station without physical walking.
        void GoVR(int i){
            if(grab && grab.Held)return;
            Vector3 forward=Vector3.ProjectOnPlane(head.forward,Vector3.up);
            if(forward.sqrMagnitude<.01f)return;
            var desired=i>=6?Vector3.back:Vector3.forward;
            transform.RotateAround(head.position,Vector3.up,Vector3.SignedAngle(forward,desired,Vector3.up));
            Vector3 dest=shop.zones[i].transform.position;
            dest.z+=i==7?-.045f:i>=6?.12f:-.16f;
            transform.position+=Vector3.ProjectOnPlane(dest-head.position,Vector3.up);
        }
        void Jump(int i){
            if(vr || i<0||i>9)return;
            var p=shop.zones[i].transform.position;
            transform.position=new Vector3(p.x,0,p.z+(i>=6?.21f:-.22f));
            head.GetComponent<Camera>().fieldOfView=73;
            head.localPosition=new Vector3(0,1.6f,0);pitch=i==9?11:i==7?30:i==8?21:27;yaw=i>=6?180:0;Look();
            messageUntil=0;
        }
        void Look(){transform.rotation=Quaternion.Euler(0,yaw,0);head.localRotation=Quaternion.Euler(pitch,0,0);}
        void Desktop(out Vector2 move,out Vector2 look,out int jump,out bool act,out bool reset){
            move=look=Vector2.zero;jump=-1;act=reset=false;
#if ENABLE_INPUT_SYSTEM
            var k=Keyboard.current;var m=Mouse.current;
            if(k!=null){
                move.x=(k.dKey.isPressed?1:0)-(k.aKey.isPressed?1:0);
                move.y=(k.wKey.isPressed?1:0)-(k.sKey.isPressed?1:0);
                act=k.eKey.isPressed||k.enterKey.isPressed||k.spaceKey.isPressed;
                reset=k.rKey.wasPressedThisFrame;if(k.tKey.wasPressedThisFrame)RunZoneTest();
                for(int i=0;i<9;i++)if(k[(Key)((int)Key.Digit1+i)].wasPressedThisFrame)jump=i;
            }
            if(k!=null&&k.digit0Key.wasPressedThisFrame)jump=9;
            if(m!=null&&m.rightButton.isPressed)look=m.delta.ReadValue()*.16f;
#elif ENABLE_LEGACY_INPUT_MANAGER || !UNITY_2019_3_OR_NEWER
            move.x=(Input.GetKey(KeyCode.D)?1:0)-(Input.GetKey(KeyCode.A)?1:0);
            move.y=(Input.GetKey(KeyCode.W)?1:0)-(Input.GetKey(KeyCode.S)?1:0);
            act=Input.GetKey(KeyCode.E)||Input.GetKey(KeyCode.Return)||Input.GetKey(KeyCode.Space);
            reset=Input.GetKeyDown(KeyCode.R);if(Input.GetKeyDown(KeyCode.T))RunZoneTest();
            for(int i=0;i<9;i++)if(Input.GetKeyDown((KeyCode)((int)KeyCode.Alpha1+i)))jump=i;
            if(Input.GetKeyDown(KeyCode.Alpha0))jump=9;
            bool looking=Input.GetMouseButton(1);
            if(looking && wasLooking) {
                Vector3 delta=Input.mousePosition-priorMouse;
                look=new Vector2(delta.x,delta.y)*.16f;
            }
            priorMouse=Input.mousePosition;wasLooking=looking;
#endif
        }
        void MouseShake(){
            if(!grab || !shop.AtShaker)return;
            bool down=false,drag=false;
            Vector2 cursor=Vector2.zero;
#if ENABLE_INPUT_SYSTEM
            var mouse=Mouse.current;
            if(mouse!=null){cursor=mouse.position.ReadValue();down=mouse.leftButton.wasPressedThisFrame;drag=mouse.leftButton.isPressed;}
#elif ENABLE_LEGACY_INPUT_MANAGER || !UNITY_2019_3_OR_NEWER
            cursor=Input.mousePosition;down=Input.GetMouseButtonDown(0);drag=Input.GetMouseButton(0);
#endif
            if(!drag){grab.EndGrab(MoriGrab.Mouse);return;}
            double now=Time.realtimeSinceStartupAsDouble;
            if(down && order.ReadyToShake){
                Vector3 pos=shop.shakerVessel.position;
                var cam=head.GetComponent<Camera>();
                Vector3 screen=cam.WorldToScreenPoint(pos);
                float scale=Screen.height*.5f/(Mathf.Tan(cam.fieldOfView*Mathf.Deg2Rad*.5f)*Mathf.Max(screen.z,.01f));
                if(screen.z>0 && Mathf.Abs(cursor.x-screen.x)<.115f*scale &&
                   Mathf.Abs(cursor.y-screen.y)<.2f*scale &&
                   grab.BeginGrab(MoriGrab.Mouse,Vector3.zero,pos,Quaternion.identity,now)){
                    pressPoint=cursor;dock=pos;
                }
            }
            if(grab.Owner==MoriGrab.Mouse){
                Vector2 shift=(cursor-pressPoint)*(1.1f/Screen.height);
                Vector3 raw=new Vector3(Mathf.Clamp(shift.x,-.26f,.26f),Mathf.Clamp(shift.y,-.115f,.3f),0);
                Vector3 pos=dock+head.right*raw.x+Vector3.up*(raw.y+.12f)+head.forward*.075f;
                grab.MoveGrab(MoriGrab.Mouse,raw,pos,Quaternion.identity,now);
            }
        }
        void TrackHead(){
#if ENABLE_VR || ENABLE_XR_MODULE || UNITY_2022_3_OR_NEWER
            var hmd=UnityEngine.XR.InputDevices.GetDeviceAtXRNode(XRNode.Head);
            Vector3 hp;Quaternion hq;
            bool posOK=hmd.TryGetFeatureValue(UnityEngine.XR.CommonUsages.devicePosition,out hp);
            if(posOK){
                if(alignOnTrack)floorOrigin=hp.y>.65f;
                if(!floorOrigin)hp.y+=1.60f;
                head.localPosition=hp;
            }
            if(hmd.TryGetFeatureValue(UnityEngine.XR.CommonUsages.deviceRotation,out hq)){
                head.localRotation=hq;
                if(alignOnTrack && posOK){GoVR(practicing?7:9);alignOnTrack=false;}
            }
#endif
        }
        void ReadXR(out Vector2 move,out bool act,out bool reset){
            act=false;reset=false;move=Vector2.zero;
#if ENABLE_VR || ENABLE_XR_MODULE || UNITY_2022_3_OR_NEWER
            var left=UnityEngine.XR.InputDevices.GetDeviceAtXRNode(XRNode.LeftHand);
            var right=UnityEngine.XR.InputDevices.GetDeviceAtXRNode(XRNode.RightHand);
            TrackHead();
            bool next,toggle;
            right.TryGetFeatureValue(UnityEngine.XR.CommonUsages.primaryButton,out next);
            left.TryGetFeatureValue(UnityEngine.XR.CommonUsages.primaryButton,out toggle);
            if(next&&!wasNext&&!order.Animating && !order.Cycle.Sealing)GoVR(order.Station(order.Step));
            if(toggle && !wasToggle)hud.Toggle();
            wasNext=next;wasToggle=toggle;
            left.TryGetFeatureValue(UnityEngine.XR.CommonUsages.primary2DAxis,out move);
            if(move.sqrMagnitude<.0324f)move=Vector2.zero;
            Vector2 turn;bool l,r;
            left.TryGetFeatureValue(UnityEngine.XR.CommonUsages.triggerButton,out l);
            right.TryGetFeatureValue(UnityEngine.XR.CommonUsages.triggerButton,out r);act=l||r;
            if(right.TryGetFeatureValue(UnityEngine.XR.CommonUsages.primary2DAxis,out turn)){
                if(Mathf.Abs(turn.x)<.32f)turnReady=0;
                if(Mathf.Abs(turn.x)>.7f && turnReady==0){
                    transform.RotateAround(head.position,Vector3.up,Mathf.Sign(turn.x)*45f);turnReady=1;
                }
            }
            right.TryGetFeatureValue(UnityEngine.XR.CommonUsages.secondaryButton,out reset);
            bool resetHeld=reset;reset=resetHeld&&!wasReset;wasReset=resetHeld;
            if(grab && grab.PinchDown && !order.Animating && !order.Cycle.Sealing){
                int goal=order.Station(order.Step);
                if(shop.Current && (int)shop.Current.id==goal)act=true;
                else GoVR(goal);
            }
#endif
        }
        string Prompt(){
            if(order.SpeedMiss&&order.age<2.6f)return "Too slow! Streak reset. Take a fresh order at 10.";
            if(order.Cycle.Running)return "Shake back and forth     "+order.Cycle.Count+" / 8";
            if(order.shaken && grab && grab.Held)return "Release the shaker and go to 09";
            if(order.Cycle.Sealing)return "Keep the lid in place until the timer ends";
            if(order.Animating)return order.action==2?"Pouring "+order.Ticket+"...":order.action<2?"Picking up the cup...":"Adding "+order.Row(order.Step).ToLower()+"...";
            if(order.LastPayment>0 && order.State==MoriOrder.Phase.Handoff)return "Payment received   +"+order.LastPayment+" coins";
            if(order.State==MoriOrder.Phase.Handoff || order.State==MoriOrder.Phase.Leaving)return order.Goal;
            if(Time.time<messageUntil)return feedback;
            int id=order.Station(order.Step);
            if(!shop.Current || (int)shop.Current.id!=id)
                return (vr?"A or pinch    /    Go to ":"Go to ")+(id+1).ToString("00")+"   "+order.Goal;
            if(order.ReadyToShake)return vr?(grab && grab.Near?"Hold Grip or pinch to grab":"Reach for the shaker at 08"):"Drag the shaker up and down eight times";
            return (vr?"Trigger or pinch":"E")+"    /    "+order.Goal;
        }
        bool testing;
        string testResult="";
        public void RunZoneTest()
        {
            if (vr || testing || !Application.isPlaying) { Debug.LogWarning("Run this test in desktop Play Mode."); return; }
            StartCoroutine(CheckContacts());
        }
        System.Collections.IEnumerator CheckContacts()
        {
            testing=true;
            bool previousOverview=overview;
            Vector3 position=transform.position;
            Quaternion rotation=transform.rotation, headRot=head.localRotation;
            Vector3 headPos=head.localPosition;
            float oldFov=head.GetComponent<Camera>().fieldOfView,oldYaw=yaw,oldPitch=pitch;
            string oldTag=gameObject.tag;
            int passed=0;
            var wait=new WaitForSeconds(.14f);
            try
            {
                Begin();
                bool correctTag=CompareTag("Player");
                var body=GetComponent<Rigidbody>();
                var capsule=GetComponent<CapsuleCollider>();
                bool rig=correctTag && body && body.isKinematic && !body.useGravity &&
                    capsule && capsule.enabled && !capsule.isTrigger && head.CompareTag("MainCamera");
                transform.position=new Vector3(-1.425f,0,.70f);
                yield return wait;
                gameObject.tag="Untagged";
                Jump(0);
                yield return wait;
                shop.Refresh();
                bool ignored=!shop.Current;
                transform.position=new Vector3(-2.375f,0,.70f);
                yield return wait;
                gameObject.tag=oldTag;
                for(int i=0;i<shop.zones.Length;i++)
                {
                    var z=shop.zones[i];
                    testResult="Checking "+(i+1)+" / 10     "+z.id;
                    Jump(i);
                    yield return wait;
                    shop.Refresh();
                    var box=z.GetComponent<BoxCollider>();
                    bool entered=box && box.isTrigger && box.enabled && shop.Current==z && z.IsCurrent &&
                        z.tag==z.StationTag && z.equipment && z.marker && z.marker.activeSelf;
                    transform.position=new Vector3(transform.position.x,0,.70f);
                    yield return wait;
                    shop.Refresh();
                    bool left=!shop.Current && !z.IsCurrent && !z.marker.activeSelf;
                    if(entered&&left)passed++;
                    else Debug.LogError("Zone "+z.id+" enter="+entered+" exit="+left+" tag="+z.tag,z);
                }
                testResult=(rig&&ignored&&passed==10?"PASS   ":"CHECK   ")+passed+"/10 zones    Rig "+rig+"    Non-player ignored "+ignored;
                Debug.Log("MORI V8  "+testResult);
            }
            finally
            {
                gameObject.tag=oldTag;
                transform.position=position;transform.rotation=rotation;
                head.localPosition=headPos;head.localRotation=headRot;head.GetComponent<Camera>().fieldOfView=oldFov;
                overview=previousOverview;yaw=oldYaw;pitch=oldPitch;
                if(storefront)storefront.SetActive(!overview);
                testing=false;messageUntil=Time.time+5f;feedback=testResult;
            }
        }
        MoriCareer career;
        MoriMenu menu;
        bool wasOpen,wasConfirm,wasCancel,stickDown;
        bool MenuFrame(){
            if(practicing || menu==null)return false;
            if(order.State==MoriOrder.Phase.Complete&&!menu.Open)menu.Show(MoriMenu.Page.Result);
            bool open=false,map=false,cancel=false,ok=false;
            int step=0,hit=-1;
            if(vr){
#if ENABLE_VR || ENABLE_XR_MODULE || UNITY_2022_3_OR_NEWER
                var left=UnityEngine.XR.InputDevices.GetDeviceAtXRNode(XRNode.LeftHand);
                var right=UnityEngine.XR.InputDevices.GetDeviceAtXRNode(XRNode.RightHand);
                bool y,a,b,lt,rt;
                left.TryGetFeatureValue(UnityEngine.XR.CommonUsages.secondaryButton,out y);
                right.TryGetFeatureValue(UnityEngine.XR.CommonUsages.primaryButton,out a);
                right.TryGetFeatureValue(UnityEngine.XR.CommonUsages.secondaryButton,out b);
                left.TryGetFeatureValue(UnityEngine.XR.CommonUsages.triggerButton,out lt);
                right.TryGetFeatureValue(UnityEngine.XR.CommonUsages.triggerButton,out rt);
                bool confirm=a||lt||rt;
                open=y&&!wasOpen;cancel=b&&!wasCancel;ok=confirm&&!wasConfirm;
                wasOpen=y;wasCancel=b;wasConfirm=confirm;
                Vector2 axis;
                if(left.TryGetFeatureValue(UnityEngine.XR.CommonUsages.primary2DAxis,out axis)){
                    if(Mathf.Abs(axis.y)<.4f)stickDown=false;
                    if(Mathf.Abs(axis.y)>.72f&&!stickDown){step=axis.y>0?-1:1;stickDown=true;}
                }
                if(grab&&grab.MenuPinch){if(menu.Open)step=1;else open=true;}
                if(grab&&grab.PinchDown&&menu.Open)ok=true;
                if(menu.Open||open){wasNext=a;wasReset=b;held=lt||rt;}
#endif
            }else{
#if ENABLE_INPUT_SYSTEM
                var k=Keyboard.current;
                if(k!=null){
                    open=k.uKey.wasPressedThisFrame;map=k.lKey.wasPressedThisFrame;
                    cancel=k.escapeKey.wasPressedThisFrame;
                    ok=k.enterKey.wasPressedThisFrame||k.eKey.wasPressedThisFrame||k.spaceKey.wasPressedThisFrame;
                    if(k.upArrowKey.wasPressedThisFrame)step=-1;
                    if(k.downArrowKey.wasPressedThisFrame)step=1;
                }
                if(Mouse.current!=null&&Mouse.current.leftButton.wasPressedThisFrame)
                    hit=hud.Hit(Mouse.current.position.ReadValue(),menu.Open);
#elif ENABLE_LEGACY_INPUT_MANAGER
                open=Input.GetKeyDown(KeyCode.U);map=Input.GetKeyDown(KeyCode.L);
                cancel=Input.GetKeyDown(KeyCode.Escape);
                ok=Input.GetKeyDown(KeyCode.Return)||Input.GetKeyDown(KeyCode.E)||Input.GetKeyDown(KeyCode.Space);
                if(Input.GetKeyDown(KeyCode.UpArrow))step=-1;
                if(Input.GetKeyDown(KeyCode.DownArrow))step=1;
                if(Input.GetMouseButtonDown(0))hit=hud.Hit(Input.mousePosition,menu.Open);
#endif
            }
            if(hit>=20 && hit-20<order.Total && !order.delivered && !order.Animating && !order.Cycle.Sealing){
                Jump(order.Station(hit-20));return true;
            }
            open|=hit==10;map|=hit==11;
            if(!menu.Open&&!open&&!map)return false;
            if(!menu.Open)career.Save();
            if(grab&&grab.Held)grab.Drop();
            if(vr)TrackHead();
            bool restart=false;
            if(map)menu.Show(MoriMenu.Page.Levels);
            else if(open){
                if(menu.Active==MoriMenu.Page.Store)menu.Back();
                else menu.Show(MoriMenu.Page.Store);
            }else if(cancel)menu.Back();
            else{
                if(step!=0)menu.Move(step);
                if(ok||hit>=0){restart=menu.Choose(hit);held=true;}
            }
            shop.MenuOpen=menu.Open;
            if(restart){
                shop.ResetDrink();order.LoadCareer(career);
                if(vr)GoVR(9);else Jump(9);
                messageUntil=0;
            }
            hud.Draw(order,Prompt(),true,menu);
            return true;
        }

        void Update(){
            if(testing)return;
            if(!shop||!head)return;
            if(!vr&&IsXR()){if(grab)grab.Drop();vr=true;hud.Build(head,true);if(practicing)ShakePractice();else Begin();}
            if(MenuFrame())return;
            bool act,reset;Vector2 move,look=Vector2.zero;int jump=-1;
            if(vr)ReadXR(out move,out act,out reset);else Desktop(out move,out look,out jump,out act,out reset);
            bool edge=act&&!held;held=act;
            if(overview){
                if(!edge&&jump<0&&move.sqrMagnitude==0)return;
                Begin();edge=false;
            }
            if(jump>=0)Jump(jump);
            if(!vr){yaw+=look.x;pitch=Mathf.Clamp(pitch-look.y,-78f,83f);Look();}
            Vector3 forward=Vector3.ProjectOnPlane(head.forward,Vector3.up).normalized;
            Vector3 delta=(forward*move.y+Vector3.Cross(Vector3.up,forward)*move.x);
            Vector3 target=transform.position+Vector3.ClampMagnitude(delta,1f)*1.48f*Time.deltaTime;
            Vector3 offset=vr?Vector3.ProjectOnPlane(head.position-transform.position,Vector3.up):Vector3.zero;
            if(!vr||move.sqrMagnitude>0){
                target.x=Mathf.Clamp(target.x+offset.x,-2.79f,2.79f)-offset.x;
                target.z=Mathf.Clamp(target.z+offset.z,-.18f,1.58f)-offset.z;
                transform.position=target;
            }
            shop.Refresh();int station=shop.Current?(int)shop.Current.id:-1;
            if(!vr)MouseShake();
            if(last!=station){last=station;messageUntil=0;}
            if(reset&&!order.delivered){
                if(practicing)ShakePractice();
                else{
                    shop.ResetDrink();messageUntil=0;
                    if(!vr)Jump(9);else GoVR(9);
                }
            }else if(edge&&shop.Current){
                shop.Interact();
                feedback=shop.Feedback;messageUntil=Time.time+1.20f;
                audioOut.PlayOneShot(shop.LastAccepted ? good : bad);
            }
            hud.Draw(order,Prompt(),true);
        }
        void OnApplicationPause(bool pause){if(pause&&career!=null&&!practicing)career.Save();}
        void OnApplicationQuit(){if(career!=null&&!practicing)career.Save();}
        void OnGUI(){
            if(vr||!shop)return;
            if(testing)GUI.Box(new Rect(Screen.width*.5f-240,32,480,42),testResult);
            else if(overview && GUI.Button(new Rect(Screen.width*.5f-132,Screen.height-72,264,48),"Start shift"))Begin();
        }
    }
}
